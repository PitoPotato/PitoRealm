using System.Text.Json;

namespace PitoRealm.Core;

public sealed class PitoRealmEngine : IDisposable
{
    private static readonly TimeSpan FocusCheckpoint = TimeSpan.FromSeconds(15);
    private readonly object gate = new();
    private readonly IGameClock clock;
    private readonly Func<bool>? focusActivity;
    private readonly Func<TimeSpan?>? awayFor;
    private readonly SqliteStore store;
    private readonly bool enableDrills;
    private readonly bool enableDrillControls;
    private DateTimeOffset observedUtc;
    private StudyTimerDay? studyTimerDay;
    private FocusStudyDay? focusStudyDay;
    private GameState? drill;
    private TimeSpan drillOffset;
    private CitySnapshot? lastScheduledWorld;
    private int backgroundRunning;
    private bool disposed;
    private readonly bool countHungerTime;
    private bool sessionPaused;
    private long foodAwake;
    private DateTimeOffset foodUtc;

    /// <param name="awayFor">
    /// How long the player has been away from the keyboard and mouse, once that passes the away limit; otherwise null.
    /// Sessions started with <see cref="StartStudySession.PauseWhenAway"/> pause from the moment the player left.
    /// </param>
    public PitoRealmEngine(EngineOptions options, IGameClock? clock = null, Func<bool>? focusActivity = null,
        Func<TimeSpan?>? awayFor = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.DatabasePath);
        this.clock = clock ?? new SystemGameClock();
        this.focusActivity = focusActivity;
        this.awayFor = awayFor;
        countHungerTime = options.CountHungerTime;
        enableDrills = options.EnableDrills;
        enableDrillControls = options.EnableDrillControls;
        observedUtc = this.clock.UtcNow.ToUniversalTime();
        store = new(options.DatabasePath);
        try
        {
            if (options.Unified)
                store.ArchiveClassic();
            store.Transaction(changes =>
            {
                DateTimeOffset now = ReadUtc(changes.State);
                if (options.Unified && changes.State.World is null)
                    WorldCity.Upgrade(changes, now);
                else if (changes.State.World is not null && changes.State.RulesVersion < WorldRules.Version)
                {
                    if (changes.State.RulesVersion < WorldRules.TimedUtilityVersion)
                        WorldCity.MigratePopulation(changes);
                    changes.State.World.Food = null;
                    changes.State.World.LegacyUtilities = true;
                    WorldCity.MigrateUtilities(changes);
                }
                Simulation.Advance(changes, now);
                if (changes.State.World is { } world)
                {
                    if (world.LegacyUtilities)
                        WorldUtilities.FinishMigration(world, WorldCity.City(changes.State), now);
                    if (world.Food is null) WorldFood.Initialize(changes, now);
                }
                if (changes.State.Focus is { } abandoned)
                    CityCommands.FinishFocus(changes, abandoned, FocusStatus.Interrupted, now, abandoned.ElapsedTicks);
                if (options.EnableStudyTracking && changes.State.Study is null)
                    StudyTracking.Initialize(changes, options.ImportStudyHistory);
                return true;
            }, () => GameState.Create(options.Seed ?? Guid.NewGuid().ToString("N"), observedUtc));
            foodAwake = this.clock.AwakeTime.Ticks;
            foodUtc = observedUtc;
        }
        catch
        {
            store.Dispose();
            throw;
        }
    }

    public void PauseHunger(bool paused)
    {
        lock (gate)
        {
            if (disposed || sessionPaused == paused) return;
            GetSnapshot();
            sessionPaused = paused;
        }
    }

    public CitySnapshot GetSnapshot(bool interaction = false) => ReadSnapshot(interaction, scheduled: false).City;

    /// <summary>Returns a snapshot and its next deadline. Clients with Focus Guard must also check for activity changes.</summary>
    public ScheduledCitySnapshot GetScheduledSnapshot(bool interaction = false) => ReadSnapshot(interaction, scheduled: true);

    private ScheduledCitySnapshot ReadSnapshot(bool interaction, bool scheduled)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            StudyTimerDay? timerDay = studyTimerDay;
            FocusStudyDay? trackedDay = focusStudyDay;
            long sampledAwake = 0;
            ScheduledCitySnapshot result = store.Transaction(changes =>
            {
                DateTimeOffset now = ReadUtc(changes.State);
                long awake = sampledAwake = clock.AwakeTime.Ticks;
                bool completed = AdvanceFocusAndCity(changes, now, awake, ref trackedDay);
                if (interaction || completed)
                    Simulation.MaybeWarn(changes, now);
                StudyTimerProgress? timerProgress = null;
                if (changes.State.Study is { } study)
                {
                    DateOnly today = StudyRules.LocalDay(now);
                    if (timerDay?.Revision != study.Revision || timerDay.Day != today)
                        timerDay = StudyTracking.TimerDay(changes, study, today);
                    long runningMs = (changes.State.Focus?.StudyDayTicks ?? 0) / TimeSpan.TicksPerMillisecond;
                    timerProgress = timerDay.Saved with { TodayMilliseconds = timerDay.Saved.TodayMilliseconds + runningMs };
                }
                CitySnapshot? reusable = scheduled && !changes.Dirty && drill is null ? lastScheduledWorld : null;
                CitySnapshot snapshot = Snapshot(changes.State, now, awake, reusable) with
                {
                    StudyRevision = changes.State.Study?.Revision ?? 0,
                    LastStudyAward = changes.State.Study?.LastAward,
                    StudyTimer = timerProgress,
                    BreakSettings = changes.State.BreakSettings,
                    StudyBreakBankMilliseconds = FocusBreakData.ToMilliseconds(
                        changes.State.Focus?.Breaks?.BankAt(changes.State, awake) ?? changes.State.StudyBreakBankTicks)
                };
                if (snapshot.World is { } live)
                    snapshot = snapshot with { World = live with { Food = live.Food with { Counting = countHungerTime && !sessionPaused } } };
                if (drill is not null)
                {
                    DateTimeOffset drillNow = now + drillOffset;
                    WorldSimulation.Advance(drill, drillNow, inclusive: true, drill: true);
                    var (district, world) = WorldCity.View(drill, drillNow);
                    snapshot = snapshot with { Districts = [district], World = world };
                }
                return new ScheduledCitySnapshot(snapshot, TimeSpan.FromTicks(awake),
                    scheduled ? NextUpdate(changes.State, now, awake, snapshot) : null);
            });
            studyTimerDay = timerDay;
            foodAwake = sampledAwake;
            foodUtc = observedUtc;
            focusStudyDay = trackedDay;
            if (scheduled)
                lastScheduledWorld = drill is null && result.City.World is not null ? result.City : null;
            return result;
        }
    }

    public CommandResult Execute(GameCommand command, string? operationId = null)
    {
        ArgumentNullException.ThrowIfNull(command);
        operationId ??= Guid.NewGuid().ToString("N");
        if (string.IsNullOrWhiteSpace(operationId) || operationId.Length > 160)
            return CommandResult.Error("invalid_operation_id");
        string request = JsonSerializer.Serialize<GameCommand>(command, SqliteStore.Json);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            FocusStudyDay? trackedDay = focusStudyDay;
            long sampledAwake = 0;
            CommandResult outcome = store.Transaction(changes =>
            {
                DateTimeOffset now = ReadUtc(changes.State);
                long awake = sampledAwake = clock.AwakeTime.Ticks;
                bool completed = AdvanceFocusAndCity(changes, now, awake, ref trackedDay);
                if (command is StartWorldDrill or EndWorldDrill or AdvanceWorldDrill)
                    return RunDrill(changes.State, command, now);
                CommandResult? receipt = changes.Receipt(operationId, request);
                if (receipt is not null)
                {
                    if (completed)
                        Simulation.MaybeWarn(changes, now);
                    return receipt;
                }

                bool common = command is StartFocus or StartStudySession or SwitchStudySubject or CancelFocus or StopFocus or SaveFocus or ConvertCoins or SetAutoTopUp
                    or ConfigureStudyBreaks or BeginStudyBreak or EndStudyBreak;
                CommandResult result = command switch
                {
                    StudyCommand study => StudyTracking.Execute(changes, study, now),
                    _ when changes.State.World is null || common => CityCommands.Execute(changes, command, now, awake, focusActivity),
                    _ when drill is null => WorldCity.Execute(changes, command, now),
                    _ => CommandResult.Error("drill_active")
                };
                if (completed || result.Success && command is StartFocus or StartStudySession or StopFocus or SaveFocus)
                    Simulation.MaybeWarn(changes, now);
                changes.SaveReceipt(operationId, request, result);
                return result;
            });
            foodAwake = sampledAwake;
            foodUtc = observedUtc;
            focusStudyDay = trackedDay;
            return outcome;
        }
    }

    private CommandResult RunDrill(GameState state, GameCommand command, DateTimeOffset now)
    {
        if (!enableDrills || state.World is not { } world)
            return CommandResult.Error("drill_unavailable");
        if (command is EndWorldDrill)
        {
            drill = null;
            drillOffset = TimeSpan.Zero;
            return CommandResult.Ok();
        }
        if (command is AdvanceWorldDrill advance)
        {
            if (!enableDrillControls || drill?.World?.Event is not { } episode)
                return CommandResult.Error("drill_controls_unavailable");
            DateTimeOffset? target = advance.Checkpoint switch
            {
                DrillCheckpoint.Combat => episode.StartsAt,
                DrillCheckpoint.Outcome => episode.RetreatAt,
                _ => null
            };
            if (target is not { } at)
                return CommandResult.Error("drill_controls_unavailable");
            if (now + drillOffset < at)
                drillOffset = at - now;
            WorldSimulation.Advance(drill, now + drillOffset, inclusive: true, drill: true);
            return CommandResult.Ok();
        }
        if (drill is not null)
            return CommandResult.Error("drill_active");
        if (command is not StartWorldDrill start || !WorldRules.EventItems.TryGetValue(start.RuleId, out WorldEventRule? rule) ||
            rule.Era != world.Era && !enableDrillControls || world.Population == 0)
            return CommandResult.Error("drill_unavailable");
        drill = JsonSerializer.Deserialize<GameState>(JsonSerializer.Serialize(state, SqliteStore.Json), SqliteStore.Json)!;
        drillOffset = TimeSpan.Zero;
        // In the outage drill, the temporary city starts with its utilities cut.
        if (rule.Kind == WorldEventKind.Riot)
        {
            drill.World!.DrillUtilitiesCut = true;
            drill.World.UtilityUnitTicks = 0;
            WorldCity.City(drill).OutageSince = now - WorldRules.OutageWarning;
        }
        WorldSimulation.BeginDrill(drill, rule, now);
        return CommandResult.Ok();
    }

    public IReadOnlyList<HistoryEntry> GetHistory(long? beforeSequence = null, int limit = 50)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, 500);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return store.ReadHistory(beforeSequence, limit);
        }
    }

    /// <summary>
    /// Copies the save to <paramref name="destination"/> while the engine keeps running. The copy is a complete
    /// database that opens like any other save. Fails if the destination already exists.
    /// </summary>
    public void Backup(string destination)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destination);
        string target = Path.GetFullPath(destination);
        if (File.Exists(target))
            throw new IOException($"'{target}' already exists.");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            store.BackupTo(target);
        }
    }

    public StudyCategories GetStudyCategories()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return store.Transaction(changes => StudyTracking.Categories(changes.State));
        }
    }

    public StudyHistoryPage GetStudyHistory(StudyHistoryCursor? before = null, int limit = 40) =>
        GetStudyHistory(before, limit, null);

    public StudyHistoryPage GetStudyHistory(StudyHistoryCursor? before, int limit, StudyHistoryFilter? filter)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, 500);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return store.Transaction(changes =>
            {
                if (changes.State.Study is null)
                    throw new InvalidOperationException("Study tracking is disabled for this save.");
                return StudyJournal.History(changes, limit, before, filter);
            });
        }
    }

    public StudyDashboard GetStudyDashboard(int historyLimit = 40) => GetStudyDashboard(historyLimit, null);

    public StudyDashboard GetStudyDashboard(int historyLimit, StudyHistoryFilter? historyFilter)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(historyLimit, 1);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return store.Transaction(changes => StudyTracking.Dashboard(changes, ReadUtc(changes.State), historyLimit, historyFilter));
        }
    }

    public async Task RunBackgroundAsync(CancellationToken cancellationToken, TimeSpan? interval = null)
    {
        if (Interlocked.Exchange(ref backgroundRunning, 1) != 0)
            throw new InvalidOperationException("The PitoRealm background loop is already running.");
        try
        {
            using var timer = new PeriodicTimer(interval ?? TimeSpan.FromSeconds(1));
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
                GetSnapshot();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            Interlocked.Exchange(ref backgroundRunning, 0);
        }
    }

    private TimeSpan? NextUpdate(GameState state, DateTimeOffset now, long awake, CitySnapshot snapshot)
    {
        TimeSpan? next = null;
        void Include(TimeSpan delay)
        {
            if (next is null || delay < next)
                next = delay < TimeSpan.Zero ? TimeSpan.Zero : delay;
        }

        if (Simulation.NextBoundary(state, now) is { } boundary)
            Include(boundary - now);
        if (drill is not null && WorldSimulation.NextBoundary(drill, now + drillOffset, drill: true) is { } drillBoundary)
            Include(drillBoundary - (now + drillOffset));
        if (state.Study is not null)
            Include(StudyRules.NextLocalDay(now) - now);
        foreach (DistrictView district in snapshot.Districts)
            if (district.ReserveMilliseconds > 0 && district.ReserveUntil is not null)
                Include(TimeSpan.FromMilliseconds(district.ReserveMilliseconds + 1));

        if (state.World?.Food is not null)
        {
            var food = WorldFood.View(WorldCity.City(state), state.World);
            if (food.Hungry && countHungerTime && !sessionPaused)
                Include(food.Remaining < FocusCheckpoint ? food.Remaining : FocusCheckpoint);
            if (food.HoursLeft is > 0 and var hours)
            {
                decimal threshold = hours > 24 ? 24 : hours > 6 ? 6 : 0;
                Include(TimeSpan.FromTicks((long)decimal.Ceiling((hours - threshold) * TimeSpan.TicksPerHour)));
            }
        }
        if (state.Focus is { } focus)
        {
            FocusBreakData? breaks = focus.Breaks;
            if (breaks is { StartedAtAwakeTicks: not null })
            {
                IncludeBreak(TimeSpan.FromTicks(breaks.EndsAtAwakeTicks - awake), breaks, sound: true);
                if (breaks.IsBankBreak)
                    Include(FocusCheckpoint - TimeSpan.FromTicks(awake - breaks.BankAccountedAt));
            }
            else if (breaks?.WaitingSinceAwakeTicks is null && !focus.GuardPausedAt.HasValue)
            {
                long elapsed = focus.RawElapsedAt(awake);
                Include(FocusCheckpoint - TimeSpan.FromTicks(elapsed - focus.ElapsedTicks));
                if (!focus.IsStopwatch)
                    Include(TimeSpan.FromTicks(focus.TargetTicks - elapsed));
                if (breaks is not null && snapshot.ActiveFocus?.StudyBreak?.UntilNextMilliseconds is not null)
                    IncludeBreak(TimeSpan.FromTicks(breaks.NextStudyTicks - elapsed), breaks,
                        sound: breaks.Settings.Mode == StudyBreakMode.Fixed);
            }
        }

        return next;

        void IncludeBreak(TimeSpan remaining, FocusBreakData breaks, bool sound)
        {
            Include(remaining);
            TimeSpan lead = TimeSpan.FromSeconds(StudyBreakSettings.WarningLeadSeconds);
            if (sound && (state.BreakSettings?.SoundEnabled ?? breaks.Settings.SoundEnabled) && remaining > lead)
                Include(remaining - lead);
        }
    }

    private DateTimeOffset ReadUtc(GameState state)
    {
        DateTimeOffset sampled = clock.UtcNow.ToUniversalTime();
        if (sampled > observedUtc)
            observedUtc = sampled;
        if (state.SimulatedUntil > observedUtc)
            observedUtc = state.SimulatedUntil;
        return observedUtc;
    }

    private bool AdvanceFocusAndCity(ChangeSet changes, DateTimeOffset now, long awake, ref FocusStudyDay? trackedDay)
    {
        GameState state = changes.State;
        if (countHungerTime && !sessionPaused && state.World?.Food is not null)
        {
            // A UTC jump or time asleep cannot extend the active interval.
            long active = Math.Clamp(awake - foodAwake, 0, (now - foodUtc).Ticks);
            changes.ActiveFoodFrom = foodUtc;
            changes.ActiveFoodUntil = foodUtc.AddTicks(active);
        }
        if (state.Focus is { } session)
        {
            bool distracted = session.GuardEnabled && focusActivity?.Invoke() == true;
            TimeSpan? away = session.PauseWhenAway && session.Breaks?.PauseStartedAt is null ? awayFor?.Invoke() : null;
            bool blocked = distracted || away.HasValue;
            if (session.Breaks?.PauseStartedAt is null && session.ObserveGuard(blocked, awake, distracted ? null : away))
            {
                // The compact checkpoint holds only the pause times. Away pauses also keep their cause and the
                // last resume, so they save the whole state; they change rarely.
                if (session.PauseWhenAway)
                {
                    // An away pause can take time back, so the saved progress must not keep it.
                    session.ElapsedTicks = Math.Min(session.ElapsedTicks, session.ElapsedAt(awake));
                    changes.Dirty = true;
                }
                else
                    changes.FocusDirty = true;
            }
            if (session.Breaks is { } breaks)
                AdvanceBreaks(changes, session, breaks, now, awake, blocked, ref trackedDay);
            long elapsed = session.RawElapsedAt(awake);
            bool complete = !session.IsStopwatch && elapsed >= session.TargetTicks;
            DateTimeOffset at = now;
            if (complete)
            {
                long overshoot = Math.Min((awake - (session.GuardPausedAt ?? awake)) + elapsed - session.TargetTicks,
                    (now - state.SimulatedUntil).Ticks);
                at = now.AddTicks(-overshoot);
                elapsed = session.TargetTicks;
            }
            ObserveStudyDay(state, session, at, elapsed, ref trackedDay);
            if (complete)
            {
                Simulation.Advance(changes, at, inclusive: false);
                CityCommands.FinishFocus(changes, session, FocusStatus.Completed, at, elapsed, awake);
                trackedDay = null;
                Simulation.Advance(changes, now);
                return true;
            }

            if (elapsed - session.ElapsedTicks >= FocusCheckpoint.Ticks)
            {
                session.ElapsedTicks = elapsed;
                changes.FocusDirty = true;
            }
        }
        else
            trackedDay = null;
        Simulation.Advance(changes, now);
        return false;
    }

    private static void AdvanceBreaks(ChangeSet changes, FocusData session, FocusBreakData breaks,
        DateTimeOffset now, long awake, bool blocked, ref FocusStudyDay? trackedDay)
    {
        while (true)
        {
            if (breaks.WaitingSinceAwakeTicks.HasValue)
                return;

            long elapsed = session.ElapsedAt(awake);
            if (breaks.StartedAtAwakeTicks.HasValue)
            {
                long end = breaks.EndsAtAwakeTicks;
                if (awake < end)
                {
                    if (breaks.IsBankBreak && awake - breaks.BankAccountedAt >= FocusCheckpoint.Ticks)
                        breaks.ChargeBank(changes, awake);
                    return;
                }

                ObserveBoundary(end, elapsed, ref trackedDay);
                breaks.End(changes, end, breaks.Settings.WaitForResume);
                if (!breaks.Settings.WaitForResume)
                {
                    session.MarkActive(end);
                    session.ObserveGuard(blocked, end);
                }
                changes.Dirty = true;
                continue;
            }

            if (elapsed < breaks.NextStudyTicks)
                return;
            if (breaks.Settings.Mode == StudyBreakMode.Accumulate)
            {
                breaks.EarnBank(changes, session, elapsed);
                return;
            }
            if (!session.IsStopwatch && breaks.NextStudyTicks >= session.TargetTicks)
                return;

            long start = (session.GuardPausedAt ?? awake) -
                (session.RawElapsedAt(awake) - breaks.NextStudyTicks);
            ObserveBoundary(start, breaks.NextStudyTicks, ref trackedDay);
            session.ElapsedTicks = breaks.NextStudyTicks;
            breaks.NextStudyTicks += breaks.IntervalTicks;
            breaks.Begin(session, start, breaks.DurationTicks);
            changes.Dirty = true;
        }

        void ObserveBoundary(long boundary, long elapsed, ref FocusStudyDay? day)
        {
            long overshoot = Math.Min(awake - boundary, (now - changes.State.SimulatedUntil).Ticks);
            ObserveStudyDay(changes.State, session, now.AddTicks(-overshoot), elapsed, ref day);
        }
    }

    private static void ObserveStudyDay(GameState state, FocusData session, DateTimeOffset at, long elapsed,
        ref FocusStudyDay? trackedDay)
    {
        if (state.Study is null)
            return;
        trackedDay = FocusStudyDay.Observe(session, trackedDay, at, elapsed);
        // Time taken back from an away pause can reach before midnight.
        session.StudyDayTicks = Math.Max(0, elapsed - trackedDay.TicksBeforeDay);
    }

    private static CitySnapshot Snapshot(GameState state, DateTimeOffset now, long awake, CitySnapshot? reusable)
    {
        if (state.World is not null)
        {
            var (district, world) = WorldCity.View(state, now, reusable);
            return new(now, state.Wallet, state.CompletedMinutes, state.AutoTopUp, state.Focus?.ToView(awake),
                state.LastFocus?.ToView(awake), [district], state.Blueprints.Select(Blueprint).ToArray(),
                state.NextNotice, null, null, null, state.HistoryVersion, world);
        }
        return new(now, state.Wallet, state.CompletedMinutes, state.AutoTopUp,
            state.Focus?.ToView(awake), state.LastFocus?.ToView(awake),
            Rules.Districts.Select(rule => ViewDistrict(state, rule, now)).ToArray(),
            state.Blueprints.Select(Blueprint).ToArray(),
            state.NextNotice, state.Pending?.ToView(),
            state.Pending is { } incident ? Simulation.Forecast(state, incident, now) : null,
            state.LastIncident?.ToView(), state.HistoryVersion);
    }

    private static BlueprintView Blueprint(BlueprintData item) => new(item.Id, item.CatalogId, item.PlacedBuildingId);

    private static DistrictView ViewDistrict(GameState state, DistrictRule rule, DateTimeOffset now)
    {
        int lots = Rules.LotsAt(rule.Id, state.CompletedMinutes);
        if (state.District(rule.Id) is not { } district)
        {
            DistrictStatus status = lots > 0 && state.District(rule.Id - 1) is not null
                ? DistrictStatus.Available : DistrictStatus.Locked;
            return new(rule.Id, status, rule.RequiredMinutes, rule.OpeningPrice, lots,
                0, Rules.BaseCapacity, Rules.BaseCapacity, 0, false, false, 0, null, null, false, 0, 0, 0, []);
        }

        bool power = district.HasPower(now);
        bool water = district.HasWater(now);
        long reserve = district.ReserveAt(now);
        var disconnected = new HashSet<string>(StringComparer.Ordinal);
        BuildingData[] loading = district.Buildings.Where(building => building.Condition != Condition.Ruined &&
            building.Item.Load > 0).OrderByDescending(building => building.Order).ToArray();
        int operatingLoad = loading.Sum(building => building.Item.Load);
        foreach (BuildingData building in loading)
        {
            if (operatingLoad <= district.OperatingCapacity)
                break;
            disconnected.Add(building.Id);
            operatingLoad -= building.Item.Load;
        }

        BuildingView[] views = district.Buildings.Select(building =>
        {
            CatalogItem item = building.Item;
            bool operational = building.Condition != Condition.Ruined && !disconnected.Contains(building.Id) &&
                (item.Kind switch
                {
                    BuildingKind.Power => power,
                    BuildingKind.Water => water,
                    BuildingKind.Capacity => power && water && building.Condition == Condition.Intact,
                    BuildingKind.Police => district.Status == DistrictStatus.Active &&
                                           Simulation.Protection(district, ProtectionKind.Police, now) > 0,
                    BuildingKind.Army => district.Status == DistrictStatus.Active &&
                                         Simulation.Protection(district, ProtectionKind.Army, now) > 0,
                    BuildingKind.Decor => item.Id == "street_tree" || power,
                    _ => power && water
                });
            DateTimeOffset? highlight = null;
            if (item.Id == "landmark_dawn" && operational &&
                state.LastFocus is { Status: FocusStatus.Completed, EndedAt: { } ended } &&
                ended.AddSeconds(5) > now)
                highlight = ended.AddSeconds(5);
            return new BuildingView(building.Id, item.Id, building.Lot, item.Lots, item.Load, item.Households,
                building.Condition, operational, building.EntitlementId, highlight);
        }).ToArray();
        return new(rule.Id, district.Status, rule.RequiredMinutes, rule.OpeningPrice, lots, district.ReservedLoad,
            district.PurchasedCapacity, district.OperatingCapacity,
            district.Buildings.Where(building => building.IsHome && building.Condition != Condition.Ruined)
                .Sum(building => building.Item.Households),
            power, water, reserve / TimeSpan.TicksPerMillisecond, district.ReserveUntil, district.OutageSince,
            district.Status == DistrictStatus.Active && reserve <= Rules.LowReserve.Ticks, district.Supplies,
            Simulation.Protection(district, ProtectionKind.Police, now),
            Simulation.Protection(district, ProtectionKind.Army, now), views);
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed)
                return;
            disposed = true;
            store.Dispose();
        }
    }
}
