using System.Diagnostics;
using PitoRealm.Core;
using PitoRealm.Desktop.Panel;
using System.Media;

namespace PitoRealm.Desktop;

/// <summary>
/// Advances the engine at simulation deadlines and projects display clocks between engine updates.
/// </summary>
internal sealed class GameService : IDisposable
{
    private readonly PitoRealmEngine engine;
    private readonly SystemGameClock clock = new();
    private readonly FocusGuard focusGuard;
    private readonly CancellationTokenSource stop = new();
    private readonly object signalGate = new();
    private readonly SemaphoreSlim wake = new(0, 1);
    private readonly object commandGate = new();
    private Task? loop;
    private CitySnapshot? latest;
    private ScheduledCitySnapshot scheduled;
    private long engineSample;
    private bool stopping;
    private int refreshRequested;
    private bool canPresent = true;
    private (string Session, long Phase)? warnedBreak;

    public GameService(EngineOptions options)
    {
        UsesUnified = options.Unified;
        HasTestControls = options.EnableDrillControls;
        focusGuard = new FocusGuard(options.DatabasePath);
        engine = new PitoRealmEngine(options, clock, focusGuard.IsBlocked, focusGuard.AwayFor);
    }

    public bool UsesUnified { get; }
    public bool HasTestControls { get; }
    public FocusGuardSettings FocusSettings => focusGuard.Settings;
    public StudyBreakSettings BreakSettings => Latest?.BreakSettings ?? StudyBreakSettings.Default;

    /// <summary>Raised after an engine update. Handlers run on a background thread and must return quickly.</summary>
    public event Action<CitySnapshot>? Updated;
    public event Action<CitySnapshot>? ClockUpdated;

    /// <summary>Raised on a background thread if the update loop stops on an error.</summary>
    public event Action<Exception>? Failed;

    public CitySnapshot? Latest => Volatile.Read(ref latest);

    public void Start() => loop ??= Task.Run(RunAsync);

    private async Task RunAsync()
    {
        try
        {
            bool signaled = true;
            while (!stop.IsCancellationRequested)
            {
                TimeSpan? delay;
                lock (commandGate)
                {
                    if (stop.IsCancellationRequested)
                        break;
                    bool guardChanged = latest?.ActiveFocus is { } guarded && Watched(guarded) &&
                        guarded.StudyBreak?.PausesStudy != true &&
                        (guarded.GuardEnabled && focusGuard.IsBlocked() ||
                         guarded.PausesWhenAway && focusGuard.AwayFor() is not null) != guarded.GuardPaused;
                    if (Interlocked.Exchange(ref refreshRequested, 0) != 0 || latest is null || guardChanged || EngineDelay() == TimeSpan.Zero)
                        Refresh(interaction: false);
                    else if (!signaled && DisplayDelay(latest) is not null)
                        Publish(scheduled.Project(clock.UtcNow, clock.AwakeTime), ClockUpdated);

                    TimeSpan? engineDelay = EngineDelay();
                    TimeSpan? displayDelay = latest!.ActiveFocus is { } focus && Watched(focus) &&
                        focus.StudyBreak?.PausesStudy != true
                        ? TimeSpan.FromSeconds(1) : DisplayDelay(latest!);
                    delay = engineDelay is null ? displayDelay :
                        displayDelay is null || engineDelay < displayDelay ? engineDelay : displayDelay;
                }
                signaled = await wake.WaitAsync(delay ?? Timeout.InfiniteTimeSpan, stop.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException) when (stop.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Failed?.Invoke(exception);
        }
    }

    /// <summary>Sessions whose pause depends on the foreground app or on input, sampled every second.</summary>
    private static bool Watched(FocusView focus) => focus.GuardEnabled || focus.PausesWhenAway;

    private TimeSpan? EngineDelay() => scheduled.WakeAfter is { } due
        ? SafeDelay(due - Stopwatch.GetElapsedTime(engineSample))
        : null;

    private static TimeSpan SafeDelay(TimeSpan due) => due <= TimeSpan.Zero ? TimeSpan.Zero :
        TimeSpan.FromTicks(Math.Clamp(due.Ticks, TimeSpan.TicksPerMillisecond, TimeSpan.TicksPerDay));

    private TimeSpan? DisplayDelay(CitySnapshot city)
    {
        if (!Volatile.Read(ref canPresent))
            return null;
        if (!UsesUnified || city.ActiveFocus is { GuardPaused: false } focus && focus.StudyBreak?.AwaitingResume != true)
            return TimeSpan.FromSeconds(1);
        if (city.World?.Food is { Hungry: true, Counting: true }) return TimeSpan.FromSeconds(1);
        if (city.World?.Event is { } episode)
        {
            DateTimeOffset deadline = episode.Stage == WorldEventStage.Warning ? episode.StartsAt : episode.RetreatAt;
            TimeSpan remaining = deadline - episode.ObservedAt;
            return remaining <= TimeSpan.FromMinutes(2) ? TimeSpan.FromSeconds(1) : TimeSpan.FromMinutes(1);
        }
        if (city.World is not null && city.Districts[0].ReserveMilliseconds is > 0 and <= 120_000)
            return TimeSpan.FromSeconds(1);
        return city.World?.Food.Draw != 0 || city.Districts.Any(district => district.ReserveUntil is not null && district.ReserveMilliseconds > 0)
            ? TimeSpan.FromMinutes(1) : null;
    }

    private CitySnapshot Refresh(bool interaction)
    {
        engineSample = Stopwatch.GetTimestamp();
        scheduled = engine.GetScheduledSnapshot(interaction);
        Publish(scheduled.City, Updated);
        return scheduled.City;
    }

    public void SetPresentationAvailable(bool available)
    {
        Volatile.Write(ref canPresent, available);
        if (available)
            RequestRefresh();
        else
            Signal();
    }

    public void PauseHunger(bool paused)
    {
        lock (commandGate)
            if (!stopping) engine.PauseHunger(paused);
        RequestRefresh();
    }

    public void RequestRefresh()
    {
        Interlocked.Exchange(ref refreshRequested, 1);
        Signal();
    }

    private void Signal()
    {
        lock (signalGate)
            if (!stopping && wake.CurrentCount == 0)
                wake.Release();
    }

    /// <summary>Use <paramref name="interaction"/> when the player opens the panel: it may publish a due warning.</summary>
    public Task<CitySnapshot> RefreshAsync(bool interaction) => Task.Run(() =>
    {
        lock (commandGate)
        {
            CitySnapshot city = Refresh(interaction);
            Signal();
            return city;
        }
    });

    public Task<CommandResult> ExecuteAsync(GameCommand command) => Task.Run(() =>
    {
        lock (commandGate)
        {
            CommandResult result = engine.Execute(command, Guid.NewGuid().ToString("N"));
            Refresh(interaction: false);
            Signal();
            return result;
        }
    });

    public Task<CommandResult> StartStudyAsync(int? minutes, FocusGuardSettings settings, string? subjectId, string? taskId) => Task.Run(() =>
    {
        lock (commandGate)
        {
            CitySnapshot current = engine.GetSnapshot();
            if (current.ActiveFocus is not null)
                return new CommandResult(false, "focus_already_running");
            FocusGuardSettings previous = focusGuard.Settings;
            focusGuard.Apply(settings);
            CommandResult result = engine.Execute(new StartStudySession(minutes, settings.Enabled)
            {
                PauseWhenAway = settings.AwayMinutes > 0,
                StudySubjectId = subjectId,
                StudyTaskId = taskId,
                Breaks = current.BreakSettings ?? StudyBreakSettings.Default
            });
            if (result.Success)
                focusGuard.Save(settings);
            else
                focusGuard.Apply(previous);
            Refresh(interaction: false);
            Signal();
            return result;
        }
    });

    /// <summary>Copies the save to a new file without pausing the city.</summary>
    public Task BackupAsync(string destination) => Task.Run(() =>
    {
        lock (commandGate)
        {
            ObjectDisposedException.ThrowIf(stopping, this);
            engine.Backup(destination);
        }
    });

    public Task<IReadOnlyList<HistoryEntry>> HistoryAsync(long? beforeSequence, int limit) =>
        Task.Run(() => engine.GetHistory(beforeSequence, limit));

    public Task<StudyCategories> StudyCategoriesAsync() => Task.Run(engine.GetStudyCategories);

    public Task<StudyHistoryPage> StudyHistoryAsync(StudyHistoryCursor before, int limit, StudyHistoryFilter? filter) =>
        Task.Run(() => engine.GetStudyHistory(before, limit, filter));

    public Task<StudyDashboard> StudyDashboardAsync(int historyLimit, StudyHistoryFilter? historyFilter) =>
        Task.Run(() => engine.GetStudyDashboard(historyLimit, historyFilter));

    private void Publish(CitySnapshot snapshot, Action<CitySnapshot>? listeners)
    {
        Volatile.Write(ref latest, snapshot);
        WarnBeforeBreakChange(snapshot);
        listeners?.Invoke(snapshot);
    }

    private void WarnBeforeBreakChange(CitySnapshot snapshot)
    {
        if (snapshot.ActiveFocus is not { StudyBreak: { } rest } focus ||
            snapshot.BreakSettings is { SoundEnabled: false })
            return;

        long? time = rest.IsResting ? rest.RemainingMilliseconds :
            rest.Mode == StudyBreakMode.Fixed && !focus.GuardPaused ? rest.UntilNextMilliseconds : null;
        var phase = (focus.Id, rest.Phase);
        if (time is > 0 and <= StudyBreakSettings.WarningLeadSeconds * 1000 && warnedBreak != phase)
        {
            warnedBreak = phase;
            (rest.IsResting ? SystemSounds.Asterisk : SystemSounds.Exclamation).Play();
        }
    }

    public void Dispose()
    {
        lock (signalGate)
            stopping = true;
        stop.Cancel();
        try
        {
            loop?.Wait(TimeSpan.FromSeconds(5));
        }
        catch (AggregateException)
        {
        }
        lock (commandGate)
        {
            try { engine.PauseHunger(true); }
            finally { engine.Dispose(); }
        }
        wake.Dispose();
        stop.Dispose();
    }
}
