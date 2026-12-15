using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using PitoRealm.Core;
using PitoRealm.Host;

(string Name, Action Run)[] scenarios =
[
    ("food UTC depletion, pause, reopening and successive active hunger rounds", FoodTimers),
    ("food counts off-screen residents and pauses for the JSON host", FoodPopulation),
    ("warning requires both the scheduled date and completed study", NoticeGate),
    ("food production, storage, purchase validation and independent upgrades", FoodStorage),
    ("food recovery, stock at a one-hour threshold and reduced demand after a loss", FoodRecovery),
    ("v6 save preserves pack value, public cars and a single food grant", FoodMigration),
    ("garage ownership, transfer, display limits, driver loss and operation replay", Garage),
    ("JSON bridge exposes new world commands, prices and catalogs", WorldBridge),
    ("focus boundaries, exact denominations and receipt replay", FocusBoundaries),
    ("deadline-driven updates idle without polling and keep focus rewards authoritative", ScheduledFocus),
    ("deadline-driven city events and accelerated drills use their own time boundaries", ScheduledCity),
    ("60 and 180 minute boundaries and a forward UTC jump", FocusPresets),
    ("sleep, UTC rollback, interrupted session and exclusive ownership", FocusPersistence),
    ("version-three saves migrate and focus checkpoints preserve progress without rewriting city JSON", CompactFocusCheckpoint),
    ("custom countdowns and stopwatch reward complete blocks exactly once", StudyModes),
    ("foreground distraction pauses qualification while the city clock keeps running", StudyGuard),
    ("fixed breaks freeze the study clock, can be skipped, and never extend rewards", FixedStudyBreaks),
    ("accumulated breaks belong to one session and never carry into the next", AccumulatedStudyBreaks),
    ("breaks do not overlap guard pauses or advance study across midnight", BreaksWithGuard),
    ("saving a countdown early pays once for study and preserves its summary", SaveStudyEarly),
    ("manual resume freezes study and spending after either kind of break expires", WaitForStudyResume),
    ("scheduled clocks project break time and wake for warnings and transitions", ScheduledStudyBreaks),
    ("old focus history migrates once and excess work reduces the remaining daily goal", StudyPlanning),
    ("study history uses exclusive cursors for entries on the same day and earlier dates", StudyHistoryPages),
    ("study analytics use exact time, rolling dates and paged history filters", StudyAnalytics),
    ("switching subject mid-session splits the minutes and keeps one session and one reward", StudySubjectSwitch),
    ("the study calendar tracks a full local year and preserves the journal day", StudyYearCalendar),
    ("study summary backfill and task reassignment preserve streaks and time totals", StudySummaryMigration),
    ("timer sessions track a subject with or without a goal", StudyTimerCategories),
    ("one-hour local streaks count timer sessions only, reset on missed dates, and award coins once", StudyStreakRewards),
    ("old saves stop counting manual time toward the streak and keep coins already paid", ManualLogMigration),
    ("a session saved before one minute leaves no history, reward or streak time", ShortSessionsDiscarded),
    ("a backup copies the running save, opens as its own city and never overwrites a file", SaveBackup),
    ("weekly goals earn up to two freezes that cover only later missed days", StreakFreezes),
    ("a rebuilt streak pays half a milestone once a month and long streaks pay recurring bonuses", StreakRebuildAndBonus),
    ("one post stops a minor raid, two a major one and three with a kit a critical one in every era", EventBalance.DefenseScales),
    ("each event has a loss cap and shelters take the residents they list", EventBalance.LossesAndShelters),
    ("the army answers riots and drills end like the real event", EventBalance.RiotsAndDrills),
    ("defenders grow with their post, kits add health and fallen defenders return", EventBalance.DefenderStrength),
    ("being away pauses from the moment input stopped and never reaches before a resume", AwayPause),
    ("timer colors accumulate daily study and reset during a session at midnight", StudyTimerDailyProgress),
    ("first home, concurrent lot purchase and reserve cap", Placement),
    ("landmark capacity, movement and single blueprint ownership", Landmarks),
    ("automatic top-up at the same instant as expiration", AutomaticTopUp),
    ("automatic top-up picks the nearest deadline across districts", AutomaticTopUpPriority),
    ("offline decay, dormant district and recovery", DecayAndRecovery),
    ("recovery window lapses to dormant and resumes the held reserve", RecoveryWindow),
    ("seeded police warning and exactly-once offline damage", PoliceIncident),
    ("an outage weakens the police before settlement", OutageWeakensDefense),
    ("army supply is consumed only when it prevents damage", ArmyIncident),
    ("barracks block alone and keep their supplies", BarracksKeepSupplies),
    ("wave damage to a utility and restoration while offline", ServiceIncident),
    ("a damaged substation disconnects the newest buildings", CapacityDamage),
    ("five 28-day budgets", Budgets),
    ("JSON bridge keeps request ids and ignores a byte order mark", BridgeProtocol),
    ("two hours per day fund the full city with streak gold, local food and a vehicle collection", LongTermCity),
    ("unified city buys each plot and advances through all seven eras", EraProgression),
    ("early fuel sites offset demand and timed reserves migrate at their original deadline", FuelReserve),
    ("electricity purchases fund net demand through construction, offline depletion and restoration", ElectricityReserve),
    ("residents cost copper, use building slots and persist independently", ResidentRecruitment),
    ("existing unified saves keep their population through the migration", ResidentMigration),
    ("purchased resident types persist and two walkers meet, greet, talk and run", ResidentTypesAndSocialLife),
    ("upgrading in place checks footprint, keeps identity and charges once", UpgradeInPlace),
    ("raid warning and live actors survive reopening until one persisted outcome", UnifiedRaid),
    ("a three-hour study session and reinforcements fit before any collapse", ResponseTime),
    ("an old ongoing raid gets a fresh warning and keeps prior damage", UpgradeOldRaidTiming),
    ("all five structure stages and test-only time controls are reversible", DrillControls),
    ("armed robberies dispatch a police car, officers on foot and a helicopter", ModernResponse),
    ("an outage leaves time to study and a riot takes four hours to ruin a home", RiotWarning),
    ("classic migration preserves holdings and reversible outage drills damage vehicles", MigrationAndRiot)
];
int failures = 0;
foreach (var scenario in scenarios)
{
    try
    {
        scenario.Run();
        Console.WriteLine($"PASS {scenario.Name}");
    }
    catch (Exception exception)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {scenario.Name}{Environment.NewLine}{exception}");
    }
}
Console.WriteLine($"{scenarios.Length - failures}/{scenarios.Length} scenarios passed.");
return failures == 0 ? 0 : 1;

static void StudySummaryMigration()
{
    using var world = new World(unified: true);
    world.ReopenForStudy();
    DateOnly yesterday = StudyRules.LocalDay(world.Clock.UtcNow);
    string subject = world.Ok(new SaveStudySubject("Physics")).EntityId!;
    string first = world.Ok(new SaveStudyTask("Read", subject, yesterday.AddDays(1), 180)).EntityId!;
    string second = world.Ok(new SaveStudyTask("Practice", subject, yesterday.AddDays(1), 180)).EntityId!;
    string session = world.Ok(new StartStudySession { StudyTaskId = first }).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(75));
    world.Ok(new SaveFocus(session));
    world.Clock.Pass(TimeSpan.FromDays(1) - TimeSpan.FromMinutes(75));
    session = world.Ok(new StartStudySession { StudyTaskId = first }).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(60));
    world.Ok(new SaveFocus(session));
    StudyDashboard original = world.Engine.GetStudyDashboard();
    Equal(2, original.Streak.Current);

    world.Engine.Dispose();
    using (var db = new SqliteConnection($"Data Source={world.Options.DatabasePath};Pooling=False"))
    {
        db.Open();
        using SqliteCommand sql = db.CreateCommand();
        sql.CommandText = """
            DROP TRIGGER study_totals_after_insert;
            DROP TRIGGER study_totals_after_reassign;
            DROP TABLE study_day_totals;
            DROP TABLE study_task_day;
            PRAGMA user_version = 4;
            """;
        sql.ExecuteNonQuery();
    }

    world.Reopen();
    StudyDashboard migrated = world.Engine.GetStudyDashboard();
    Equal(original.Streak.Current, migrated.Streak.Current);
    Equal(original.Streak.Best, migrated.Streak.Best);
    Equal(60L, migrated.Streak.TodayMinutes);
    Equal(135L, migrated.Tasks.Single(row => row.Task.Id == first).Minutes);

    world.Ok(new UpdateStudyEntry(migrated.History[0].Id, subject, second, "new task"));
    StudyDashboard reassigned = world.Engine.GetStudyDashboard();
    Equal(75L, reassigned.Tasks.Single(row => row.Task.Id == first).Minutes);
    Equal(60L, reassigned.Tasks.Single(row => row.Task.Id == second).Minutes);
    Equal(60L, reassigned.Streak.TodayMinutes);
    Equal(2, reassigned.Streak.Current);
    world.Ok(new UpdateStudyEntry(migrated.History[0].Id, subject, null, "subject only"));
    Equal(0L, world.Engine.GetStudyDashboard().Tasks.Single(row => row.Task.Id == second).Minutes);
}

static void StudyHistoryPages()
{
    using var world = new World(unified: true);
    world.ReopenForStudy();
    DateOnly today = StudyRules.LocalDay(world.Clock.UtcNow);
    string subject = world.Ok(new SaveStudySubject("Physics")).EntityId!;
    string task = world.Ok(new SaveStudyTask("Practice", subject, today, 100)).EntityId!;
    foreach (int day in new[] { -1, 0, -2, 0, -1, 0, -2, -2 })
        world.Ok(new LogStudy(today.AddDays(day), 10, subject, task, day.ToString()));

    StudyDashboard all = world.Engine.GetStudyDashboard(20);
    StudyDashboard first = world.Engine.GetStudyDashboard(2);
    True(first.HasMoreHistory);
    var result = new List<string>(first.History.Select(entry => entry.Id));
    StudyHistoryCursor? next = first.HistoryCursor;
    int pages = 0;
    while (next is { } cursor && pages++ < 5)
    {
        StudyHistoryPage page = world.Engine.GetStudyHistory(cursor, 2);
        Equal(first.Revision, page.Revision);
        result.AddRange(page.Entries.Select(entry => entry.Id));
        next = page.Next;
    }
    True(next is null);
    True(all.History.Select(entry => entry.Id).SequenceEqual(result));
    StudyCategories categories = world.Engine.GetStudyCategories();
    Equal(all.Revision, categories.Revision);
    Equal(task, categories.Tasks.Single().Id);
    Equal(subject, categories.Subjects.Single().Id);
}

static void StudyAnalytics()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 14, 8));
    world.ReopenForStudy();
    StudyDashboard empty = world.Engine.GetStudyDashboard();
    DateOnly today = empty.Today;
    Equal(0L, empty.TodayPeriod!.ElapsedMilliseconds);
    Equal(0, empty.LastSevenDays!.Subjects.Count);
    Equal(7, empty.LastSevenDays.Days.Count);

    string math = world.Ok(new SaveStudySubject("Math")).EntityId!;
    string english = world.Ok(new SaveStudySubject("English")).EntityId!;
    world.Ok(new LogStudy(today.AddDays(-7), 100, math, null, null));
    world.Ok(new LogStudy(today.AddDays(-6), 10, math, null, null));
    world.Ok(new LogStudy(today.AddDays(-1), 20, math, null, null));
    world.Ok(new LogStudy(today.AddDays(-1), 15, null, null, null));
    string running = world.Ok(new StartStudySession { StudySubjectId = math }).EntityId!;
    world.Clock.Pass(TimeSpan.FromSeconds(75));
    Equal(0L, world.Engine.GetStudyDashboard().TodayPeriod!.SessionCount);
    world.Ok(new SaveFocus(running));
    string englishSession = world.Ok(new StartStudySession { StudySubjectId = english }).EntityId!;
    world.Clock.Pass(TimeSpan.FromSeconds(75));
    world.Ok(new SaveFocus(englishSession));
    string discarded = world.Ok(new StartStudySession { StudySubjectId = english }).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(1));
    world.Ok(new CancelFocus(discarded));

    StudyDashboard data = world.Engine.GetStudyDashboard();
    StudyPeriod day = data.TodayPeriod!;
    Equal(150_000L, day.ElapsedMilliseconds);
    Equal(2L, day.SessionCount);
    True(day.Subjects.All(subject => subject.ElapsedMilliseconds == 75_000 && subject.Share == 0.5));
    Equal(2, day.Subjects.Count);
    Equal(150_000L, data.CalendarWeek!.ElapsedMilliseconds);
    Equal(2L, data.WeekMinutes);

    StudyPeriod recent = data.LastSevenDays!;
    Equal(today.AddDays(-6), recent.Start);
    Equal(today, recent.End);
    Equal(5L, recent.SessionCount);
    Equal(2_850_000L, recent.ElapsedMilliseconds);
    Equal(recent.ElapsedMilliseconds, recent.Days.Sum(bucket => bucket.ElapsedMilliseconds));
    True(recent.Subjects.Select(subject => subject.SubjectId).SequenceEqual(new[] { math, null, english }));

    var mathFilter = new StudyHistoryFilter(recent.Start, recent.End, MatchSubject: true, SubjectId: math);
    StudyDashboard first = world.Engine.GetStudyDashboard(1, mathFilter);
    Equal(englishSession, first.LastSessionToday!.Id);
    var mathEntries = new List<StudyEntry>(first.History);
    StudyHistoryCursor? next = first.HistoryCursor;
    while (next is { } cursor && mathEntries.Count <= recent.SessionCount)
    {
        StudyHistoryPage page = world.Engine.GetStudyHistory(cursor, 1, mathFilter);
        mathEntries.AddRange(page.Entries);
        next = page.Next;
    }
    Equal(null, next);
    Equal(3, mathEntries.Select(entry => entry.Id).Distinct().Count());
    True(mathEntries.All(entry => entry.SubjectId == math && entry.Day >= recent.Start));
    Equal(recent.Subjects[0].ElapsedMilliseconds, mathEntries.Sum(entry => entry.ElapsedMilliseconds));

    var uncategorized = new StudyHistoryFilter(recent.Start, recent.End, MatchSubject: true);
    Equal(900_000L, world.Engine.GetStudyHistory(null, 40, uncategorized).Entries.Single().ElapsedMilliseconds);
    DateOnly yesterday = today.AddDays(-1);
    Equal(2, world.Engine.GetStudyHistory(null, 40, new(yesterday, yesterday)).Entries.Count);
    world.Ok(new UpdateStudyEntry(englishSession, null, null, "Reclassified"));
    StudyDashboard updated = world.Engine.GetStudyDashboard(40, uncategorized);
    Equal(2, updated.History.Count);
    Equal(0.5, updated.TodayPeriod!.Subjects.Single(subject => subject.SubjectId is null).Share);
}

static void StudySubjectSwitch()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 14, 8));
    world.ReopenForStudy();
    string math = world.Ok(new SaveStudySubject("Math")).EntityId!;
    string english = world.Ok(new SaveStudySubject("English")).EntityId!;
    string reading = world.Ok(new SaveStudyTask("Read chapter 3", english, null, null)).EntityId!;
    string session = world.Ok(new StartStudySession(30) { StudySubjectId = math }).EntityId!;

    // Under a minute on the first choice only corrects it.
    world.Clock.Pass(TimeSpan.FromSeconds(20));
    world.Ok(new SwitchStudySubject(session) { StudySubjectId = english });
    world.Clock.Pass(TimeSpan.FromMinutes(10));
    world.Ok(new SwitchStudySubject(session) { StudyTaskId = reading });
    Equal(reading, world.Snapshot().ActiveFocus!.StudyTaskId);
    Equal(english, world.Snapshot().ActiveFocus!.StudySubjectId);
    world.Ok(new SwitchStudySubject(session) { StudySubjectId = math });
    True(!world.Engine.Execute(new SwitchStudySubject(session) { StudySubjectId = "missing" }).Success);
    world.Clock.Pass(TimeSpan.FromMinutes(20));

    CitySnapshot done = world.Snapshot();
    Equal(FocusStatus.Completed, done.LastFocus!.Status);
    Equal(new Coins(Copper: 1), done.LastFocus.RewardCoins);
    StudyPeriod day = world.Engine.GetStudyDashboard().TodayPeriod!;
    Equal(1L, day.SessionCount);
    Equal(1_800_000L, day.ElapsedMilliseconds);
    Equal(1_180_000L, day.Subjects.Single(subject => subject.SubjectId == math).ElapsedMilliseconds);
    Equal(620_000L, day.Subjects.Single(subject => subject.SubjectId == english).ElapsedMilliseconds);
    True(!world.Engine.Execute(new SwitchStudySubject(session) { StudySubjectId = english }).Success);
}

static void StudyYearCalendar()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2028, 2, 29, 23, 58));
    world.ReopenForStudy();
    DateOnly leapDay = new(2028, 2, 29);
    DateOnly first = new(2027, 3, 1);
    var historyFilter = new StudyHistoryFilter(leapDay, leapDay);
    IReadOnlyList<StudyDayTotal> empty = world.Engine.GetStudyDashboard().YearDays;
    Equal(366, empty.Count);
    Equal(first, empty[0].Day);
    Equal(leapDay, empty[^1].Day);
    True(empty.All(day => day.ElapsedMilliseconds == 0));

    string math = world.Ok(new SaveStudySubject("Math")).EntityId!;
    world.Ok(new LogStudy(first.AddDays(-1), 120, null, null, null));
    world.Ok(new LogStudy(first, 40, math, null, null));
    world.Ok(new LogStudy(first, 20, null, null, null));
    world.Ok(new LogStudy(leapDay, 30, math, null, null));
    IReadOnlyList<StudyDayTotal> logged = world.Engine.GetStudyDashboard(1, historyFilter).YearDays;
    Equal(3_600_000L, logged[0].ElapsedMilliseconds);
    Equal(0L, logged[1].ElapsedMilliseconds);
    Equal(1_800_000L, logged[^1].ElapsedMilliseconds);
    Equal(5_400_000L, logged.Sum(day => day.ElapsedMilliseconds));

    world.Ok(new StartStudySession(4) { StudySubjectId = math });
    world.Clock.Pass(TimeSpan.FromMinutes(4));
    Equal(FocusStatus.Completed, world.Snapshot().LastFocus!.Status);
    StudyDashboard afterMidnight = world.Engine.GetStudyDashboard();
    DateOnly today = leapDay.AddDays(1);
    Equal(first.AddDays(1), afterMidnight.YearDays[0].Day);
    Equal(new StudyDayTotal(leapDay, 1_800_000L), afterMidnight.YearDays[^2]);
    Equal(new StudyDayTotal(today, 240_000L), afterMidnight.YearDays[^1]);
    Equal(afterMidnight.YearDays[^1].ElapsedMilliseconds,
        world.Engine.GetStudyHistory(null, 40, new(today, today)).Entries.Single().ElapsedMilliseconds);
}

static void CompactFocusCheckpoint()
{
    using var world = new World(unified: true);
    string connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = world.Options.DatabasePath,
        Pooling = false
    }.ToString();

    world.Engine.Dispose();
    using var database = new SqliteConnection(connectionString);
    database.Open();
    using SqliteCommand query = database.CreateCommand();
    query.CommandText = "DROP TABLE focus_checkpoint; PRAGMA user_version = 3;";
    query.ExecuteNonQuery();
    world.Reopen();
    world.Ok(new StartStudySession(30));
    query.CommandText = "SELECT payload FROM city_state WHERE id = 1";
    string payload = (string)query.ExecuteScalar()!;

    world.Clock.Pass(TimeSpan.FromSeconds(15));
    Equal(15_000L, world.Engine.GetScheduledSnapshot().City.ActiveFocus!.ElapsedMilliseconds);
    Equal(payload, (string)query.ExecuteScalar()!);
    query.CommandText = "SELECT elapsed_ticks FROM focus_checkpoint WHERE id = 1";
    Equal(TimeSpan.FromSeconds(15).Ticks, (long)query.ExecuteScalar()!);

    world.Clock.Pass(TimeSpan.FromSeconds(7));
    world.Reopen();
    CitySnapshot reopened = world.Snapshot();
    Equal(FocusStatus.Interrupted, reopened.LastFocus!.Status);
    Equal(15_000L, reopened.LastFocus.ElapsedMilliseconds);
    Equal(default(Coins), reopened.Wallet);
    query.CommandText = "SELECT COUNT(*) FROM focus_checkpoint";
    Equal(0L, (long)query.ExecuteScalar()!);
}

static void ScheduledFocus()
{
    bool blocked = false;
    using var world = new World(unified: true, focusActivity: () => blocked);
    Equal<TimeSpan?>(null, world.Engine.GetScheduledSnapshot().WakeAfter);

    world.Ok(new StartStudySession(1));
    ScheduledCitySnapshot start = world.Engine.GetScheduledSnapshot();
    Equal<TimeSpan?>(TimeSpan.FromSeconds(15), start.WakeAfter);
    world.Clock.Pass(TimeSpan.FromSeconds(4));
    CitySnapshot display = start.Project(world.Clock.UtcNow, world.Clock.AwakeTime);
    Equal(56_000L, display.ActiveFocus!.RemainingMilliseconds);
    True(ReferenceEquals(start.City.Districts, display.Districts));
    world.Clock.Pass(TimeSpan.FromMinutes(30), awake: false);
    Equal(56_000L, start.Project(world.Clock.UtcNow, world.Clock.AwakeTime).ActiveFocus!.RemainingMilliseconds);
    Equal<TimeSpan?>(TimeSpan.FromSeconds(11), world.Engine.GetScheduledSnapshot().WakeAfter);

    world.Clock.Pass(TimeSpan.FromSeconds(59) - world.Clock.AwakeTime);
    Equal<TimeSpan?>(TimeSpan.FromSeconds(1), world.Engine.GetScheduledSnapshot().WakeAfter);
    world.Clock.Pass(TimeSpan.FromSeconds(1));
    Equal(FocusStatus.Completed, world.Engine.GetScheduledSnapshot().City.LastFocus!.Status);
    Equal<TimeSpan?>(null, world.Engine.GetScheduledSnapshot().WakeAfter);
    Equal(1, world.Engine.GetHistory().Count(entry => entry.EventType == "focus_completed"));

    world.Ok(new StartStudySession(1, GuardEnabled: true));
    Equal<TimeSpan?>(TimeSpan.FromSeconds(15), world.Engine.GetScheduledSnapshot().WakeAfter);
    blocked = true;
    world.Clock.Pass(TimeSpan.FromSeconds(1));
    ScheduledCitySnapshot paused = world.Engine.GetScheduledSnapshot();
    True(paused.City.ActiveFocus!.GuardPaused);
    Equal<TimeSpan?>(null, paused.WakeAfter);
    world.Clock.Pass(TimeSpan.FromMinutes(5));
    Equal(paused.City.ActiveFocus, paused.Project(world.Clock.UtcNow, world.Clock.AwakeTime).ActiveFocus);
    blocked = false;
    True(!world.Engine.GetScheduledSnapshot().City.ActiveFocus!.GuardPaused);
}

static void ScheduledCity()
{
    using var world = new World(unified: true, drills: true, controls: true);
    for (int i = 0; i < 9; i++)
        world.Earn(30);
    world.Ok(new BuyLand(0));
    world.Ok(new PurchaseBuilding("camp_shelter", 1, 0));
    world.Ok(new RecruitResidents());
    ScheduledCitySnapshot living = world.Engine.GetScheduledSnapshot();
    Equal<TimeSpan?>(TimeSpan.FromHours(72), living.WakeAfter);
    Equal<TimeSpan?>(TimeSpan.FromDays(7), living.City.NextNoticeAt - living.City.Now);
    world.Clock.Pass(TimeSpan.FromMilliseconds(250));
    ScheduledCitySnapshot steady = world.Engine.GetScheduledSnapshot();
    True(ReferenceEquals(living.City.Districts[0].Buildings, steady.City.Districts[0].Buildings));
    True(ReferenceEquals(living.City.World!.Residents, steady.City.World!.Residents));
    Equal(living.City.Districts[0].ReserveMilliseconds - 250, steady.City.Districts[0].ReserveMilliseconds);

    world.Ok(new StartWorldDrill("era_0_critical"));
    ScheduledCitySnapshot warning = world.Engine.GetScheduledSnapshot();
    Equal<TimeSpan?>(TimeSpan.FromSeconds(6), warning.WakeAfter);
    world.Ok(new AdvanceWorldDrill(DrillCheckpoint.Combat));
    ScheduledCitySnapshot fight = world.Engine.GetScheduledSnapshot();
    Equal<TimeSpan?>(TimeSpan.FromSeconds(1), fight.WakeAfter);
    world.Clock.Pass(TimeSpan.FromSeconds(1));
    Equal(fight.City.World!.Event!.Tick + 1, world.Engine.GetScheduledSnapshot().City.World!.Event!.Tick);
    world.Ok(new EndWorldDrill());
    world.Ok(new BuyLand(1));
    world.Ok(new PurchaseBuilding("camp_woodpile", 1, 1));
    world.Clock.GoTo(living.City.NextNoticeAt!.Value);
    Equal(WorldEventStage.Warning, world.Engine.GetScheduledSnapshot().City.World!.Event!.Stage);
}

static void FocusBoundaries()
{
    using var world = new World();
    Equal(default(Coins), world.Snapshot().Wallet);
    Equal("invalid_focus_preset", world.Engine.Execute(new StartFocus(90)).Code);
    string session = world.Ok(new StartFocus(30), "start-one").EntityId!;
    Equal(session, world.Ok(new StartFocus(30), "start-one").EntityId);
    Equal("operation_conflict", world.Engine.Execute(new StartFocus(60), "start-one").Code);
    Equal("focus_already_running", world.Engine.Execute(new StartFocus(60)).Code);
    world.Clock.Pass(TimeSpan.FromMinutes(30) - TimeSpan.FromSeconds(1));
    Equal(1_000L, world.Snapshot().ActiveFocus!.RemainingMilliseconds);
    world.Ok(new CancelFocus(session));
    Equal(FocusStatus.Cancelled, world.Snapshot().LastFocus!.Status);
    Equal(0L, world.Snapshot().CompletedFocusMinutes);

    session = world.Ok(new StartFocus(30)).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(30));
    world.Ok(new CancelFocus(session), "end-at-boundary");
    world.Ok(new CancelFocus(session), "end-at-boundary");
    world.Earn(60);
    world.Earn(180);
    Equal(new Coins(1, 1, 1), world.Snapshot().Wallet);
    Equal(270L, world.Snapshot().CompletedFocusMinutes);
    Equal("invalid_conversion", world.Engine.Execute(new ConvertCoins(Currency.Copper, Currency.Silver, 1)).Code);
    Equal("invalid_conversion", world.Engine.Execute(new ConvertCoins(Currency.Gold, Currency.Copper, 1)).Code);
    world.Ok(new ConvertCoins(Currency.Gold, Currency.Silver, 1), "exchange");
    world.Ok(new ConvertCoins(Currency.Gold, Currency.Silver, 1), "exchange");
    world.Ok(new ConvertCoins(Currency.Silver, Currency.Copper, 1));
    Equal(new Coins(4, 4), world.Snapshot().Wallet);
    Equal(3, world.Engine.GetHistory().Count(entry => entry.EventType == "focus_completed"));
    HistoryEntry newest = world.Engine.GetHistory(limit: 1).Single();
    True(world.Engine.GetHistory(newest.Sequence, 1).Single().Sequence < newest.Sequence);
}

static void FocusPresets()
{
    using var world = new World();
    Coins expected = default;
    foreach ((int minutes, Coins reward) in new[] { (60, new Coins(Silver: 1)), (180, new Coins(Gold: 1)) })
    {
        string early = world.Ok(new StartFocus(minutes)).EntityId!;
        world.Clock.Pass(TimeSpan.FromMinutes(minutes) - TimeSpan.FromSeconds(1));
        world.Ok(new CancelFocus(early));
        Equal(FocusStatus.Cancelled, world.Snapshot().LastFocus!.Status);
        Equal(expected, world.Snapshot().Wallet);

        string onTime = world.Ok(new StartFocus(minutes)).EntityId!;
        world.Clock.Pass(TimeSpan.FromMinutes(minutes));
        world.Ok(new CancelFocus(onTime));
        expected += reward;
        Equal(FocusStatus.Completed, world.Snapshot().LastFocus!.Status);
        Equal(expected, world.Snapshot().Wallet);
    }
    Equal(240L, world.Snapshot().CompletedFocusMinutes);

    world.Ok(new StartFocus(30));
    world.Clock.Pass(TimeSpan.FromMinutes(15));
    world.Clock.Pass(TimeSpan.FromHours(24), awake: false);
    Equal(900_000L, world.Snapshot().ActiveFocus!.RemainingMilliseconds);
    world.Clock.Pass(TimeSpan.FromMinutes(15));
    Equal(FocusStatus.Completed, world.Snapshot().LastFocus!.Status);
    Equal(expected + new Coins(1), world.Snapshot().Wallet);
}

static void FocusPersistence()
{
    using var world = new World();
    world.Ok(new StartFocus(30));
    world.Clock.Pass(TimeSpan.FromMinutes(15));
    world.Clock.Pass(TimeSpan.FromHours(3), awake: false);
    Equal(900_000L, world.Snapshot().ActiveFocus!.RemainingMilliseconds);
    DateTimeOffset lastSeen = world.Snapshot().Now;
    world.Clock.UtcNow -= TimeSpan.FromDays(1);
    Equal(lastSeen, world.Snapshot().Now);
    try
    {
        using var duplicate = new PitoRealmEngine(world.Options, world.Clock);
        throw new Exception("A second engine acquired the same profile.");
    }
    catch (IOException)
    {
    }
    world.Reopen();
    Equal(FocusStatus.Interrupted, world.Snapshot().LastFocus!.Status);
    Equal(default(Coins), world.Snapshot().Wallet);
    world.Earn(30);
    world.Reopen();
    Equal(FocusStatus.Completed, world.Snapshot().LastFocus!.Status);
    Equal(new Coins(1), world.Snapshot().Wallet);
}

static void StudyModes()
{
    using var world = new World(unified: true);
    Equal("invalid_focus_duration", world.Engine.Execute(new StartStudySession(0)).Code);
    Equal("invalid_focus_duration", world.Engine.Execute(new StartStudySession(721)).Code);
    Equal("focus_guard_unavailable", world.Engine.Execute(new StartStudySession(30, GuardEnabled: true)).Code);
    string early = world.Ok(new StartStudySession(90)).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(89));
    Equal("focus_not_stopwatch", world.Engine.Execute(new StopFocus(early)).Code);
    world.Ok(new CancelFocus(early));
    Equal(default(Coins), world.Snapshot().Wallet);

    world.Ok(new StartStudySession(25));
    world.Clock.Pass(TimeSpan.FromMinutes(25));
    Equal(default(Coins), world.Snapshot().Wallet);
    Equal(25L, world.Snapshot().CompletedFocusMinutes);

    world.Ok(new StartStudySession(270));
    Equal(new Coins(1, 1, 1), world.Snapshot().ActiveFocus!.RewardCoins);
    world.Clock.Pass(TimeSpan.FromMinutes(270));
    Equal(new Coins(1, 1, 1), world.Snapshot().Wallet);

    string session = world.Ok(new StartStudySession()).EntityId!;
    True(world.Snapshot().ActiveFocus!.IsStopwatch);
    world.Clock.Pass(TimeSpan.FromMinutes(272) + TimeSpan.FromSeconds(20));
    Equal(16_340_000L, world.Snapshot().ActiveFocus!.ClockMilliseconds);
    Equal(new Coins(1, 1, 1), world.Snapshot().Wallet);
    world.Ok(new StopFocus(session), "study-stop-once");
    world.Ok(new StopFocus(session), "study-stop-once");
    world.Ok(new StopFocus(session), "study-stop-retry");
    Equal(new Coins(2, 2, 2), world.Snapshot().Wallet);
    Equal(567L, world.Snapshot().CompletedFocusMinutes);
    Equal(new Coins(1, 1, 1), world.Snapshot().LastFocus!.RewardCoins);

    world.Ok(new StartStudySession());
    world.Clock.Pass(TimeSpan.FromMinutes(35));
    world.Reopen();
    Equal(FocusStatus.Interrupted, world.Snapshot().LastFocus!.Status);
    Equal(new Coins(2, 2, 2), world.Snapshot().Wallet);
}

static void StudyGuard()
{
    bool blocked = false;
    int readings = 0;
    using var world = new World(unified: true, focusActivity: () =>
    {
        readings++;
        return blocked;
    });
    world.Ok(new StartStudySession(1));
    world.Clock.Pass(TimeSpan.FromMinutes(1));
    Equal(FocusStatus.Completed, world.Snapshot().LastFocus!.Status);
    Equal(0, readings);

    world.Ok(new StartStudySession(30, GuardEnabled: true));
    world.Clock.Pass(TimeSpan.FromMinutes(20));
    blocked = true;
    True(world.Snapshot().ActiveFocus!.GuardPaused);
    DateTimeOffset now = world.Snapshot().Now;
    world.Clock.Pass(TimeSpan.FromHours(2));
    Equal(now.AddHours(2), world.Snapshot().Now);
    Equal(600_000L, world.Snapshot().ActiveFocus!.RemainingMilliseconds);
    blocked = false;
    True(!world.Snapshot().ActiveFocus!.GuardPaused);
    world.Clock.Pass(TimeSpan.FromMinutes(10));
    Equal(new Coins(1), world.Snapshot().Wallet);

    blocked = true;
    string session = world.Ok(new StartStudySession(GuardEnabled: true)).EntityId!;
    world.Clock.Pass(TimeSpan.FromHours(1));
    Equal(0L, world.Snapshot().ActiveFocus!.ElapsedMilliseconds);
    blocked = false;
    world.Snapshot();
    world.Clock.Pass(TimeSpan.FromHours(1), awake: false);
    world.Clock.Pass(TimeSpan.FromMinutes(30));
    world.Ok(new StopFocus(session));
    Equal(new Coins(2), world.Snapshot().Wallet);
}

static void FixedStudyBreaks()
{
    using var world = new World(unified: true);
    world.ReopenForStudy();
    var minute = TimeSpan.FromMinutes(1);
    const long ms = 60_000;
    var settings = StudyBreakSettings.Default;
    world.Ok(new ConfigureStudyBreaks(settings));
    Equal("invalid_study_break_settings", world.Engine.Execute(new ConfigureStudyBreaks(settings with { BreakMinutes = 0 })).Code);
    Coins initialWallet = world.Snapshot().Wallet;
    string id = world.Ok(new StartStudySession(180)).EntityId!;

    world.Clock.Pass(44 * minute);
    Equal(ms, world.Snapshot().ActiveFocus!.StudyBreak!.UntilNextMilliseconds);
    world.Clock.Pass(2 * minute);
    CitySnapshot snapshot = world.Snapshot();
    True(snapshot.ActiveFocus!.StudyBreak!.IsResting);
    Equal(14 * ms, snapshot.ActiveFocus.StudyBreak.RemainingMilliseconds);
    Equal(135 * ms, snapshot.ActiveFocus.RemainingMilliseconds);
    Equal(45 * ms, snapshot.StudyTimer!.TodayMilliseconds);
    Equal(initialWallet, snapshot.Wallet);
    world.Clock.Pass(2 * minute, awake: false);
    Equal(14 * ms, world.Snapshot().ActiveFocus!.StudyBreak!.RemainingMilliseconds);

    world.Ok(new EndStudyBreak(id), "skip-break");
    world.Ok(new EndStudyBreak(id), "skip-break");
    Equal(0L, world.Snapshot().StudyBreakBankMilliseconds);
    world.Clock.Pass(45 * minute);
    Equal(15 * ms, world.Snapshot().ActiveFocus!.StudyBreak!.RemainingMilliseconds);
    world.Clock.Pass(15 * minute);
    Equal(false, world.Snapshot().ActiveFocus!.StudyBreak!.IsResting);
    world.Clock.Pass(105 * minute);
    snapshot = world.Snapshot();
    Equal(null, snapshot.ActiveFocus);
    Equal(180L, snapshot.CompletedFocusMinutes);
    Equal(new Coins(Gold: 1), snapshot.LastFocus!.RewardCoins);
    Equal(180 * ms, world.Engine.GetStudyDashboard().History.Single().ElapsedMilliseconds);

    world.Ok(new StartStudySession(360));
    world.Clock.Pass(464 * minute);
    Equal(ms, world.Snapshot().ActiveFocus!.RemainingMilliseconds);
    world.Clock.Pass(minute);
    Equal(new Coins(Gold: 2), world.Snapshot().LastFocus!.RewardCoins);
    Equal(540L, world.Snapshot().CompletedFocusMinutes);
}

static void AccumulatedStudyBreaks()
{
    using var world = new World(unified: true);
    world.ReopenForStudy();
    var minute = TimeSpan.FromMinutes(1);
    const long ms = 60_000;
    var settings = new StudyBreakSettings(StudyBreakMode.Accumulate, StudyMinutes: 30, BreakMinutes: 10);
    world.Ok(new ConfigureStudyBreaks(settings));
    string id = world.Ok(new StartStudySession()).EntityId!;
    Equal("study_break_unavailable", world.Engine.Execute(new BeginStudyBreak(id)).Code);
    world.Clock.Pass(60 * minute);
    CitySnapshot snapshot = world.Snapshot();
    Equal(20 * ms, snapshot.StudyBreakBankMilliseconds);
    Equal(false, snapshot.ActiveFocus!.StudyBreak!.IsResting);
    world.Ok(new BeginStudyBreak(id));
    world.Clock.Pass(6 * minute);
    Equal(60 * ms, world.Snapshot().ActiveFocus!.ElapsedMilliseconds);
    Equal(14 * ms, world.Snapshot().StudyBreakBankMilliseconds);
    world.Ok(new EndStudyBreak(id));
    world.Clock.Pass(30 * minute);
    Equal(24 * ms, world.Snapshot().StudyBreakBankMilliseconds);

    world.Ok(new BeginStudyBreak(id));
    world.Clock.Pass(4 * minute);
    world.Ok(new StopFocus(id));
    // Unused break time ends with its session: the summary keeps it, the bank empties.
    Equal(0L, world.Snapshot().StudyBreakBankMilliseconds);
    Equal(20 * ms, world.Snapshot().LastFocus!.TimerSummary!.BreakBalanceMilliseconds);
    Equal(90 * ms, world.Snapshot().LastFocus!.ElapsedMilliseconds);
    Equal(new Coins(Copper: 1, Silver: 1), world.Snapshot().LastFocus!.RewardCoins);
    world.Reopen();
    Equal(settings, world.Snapshot().BreakSettings);
    Equal(0L, world.Snapshot().StudyBreakBankMilliseconds);

    // A new session starts with no break time and a full study interval to earn the first credit.
    id = world.Ok(new StartStudySession(60)).EntityId!;
    Equal("study_break_unavailable", world.Engine.Execute(new BeginStudyBreak(id)).Code);
    world.Clock.Pass(29 * minute);
    Equal(0L, world.Snapshot().StudyBreakBankMilliseconds);
    world.Clock.Pass(minute);
    Equal(10 * ms, world.Snapshot().StudyBreakBankMilliseconds);
    world.Ok(new BeginStudyBreak(id));
    world.Clock.Pass(3 * minute);
    Equal(7 * ms, world.Snapshot().StudyBreakBankMilliseconds);

    // Closing the app interrupts the session, and its break time goes with it.
    world.Reopen();
    Equal(FocusStatus.Interrupted, world.Snapshot().LastFocus!.Status);
    Equal(0L, world.Snapshot().StudyBreakBankMilliseconds);
    id = world.Ok(new StartStudySession(20)).EntityId!;
    Equal("study_break_unavailable", world.Engine.Execute(new BeginStudyBreak(id)).Code);
    world.Clock.Pass(20 * minute);
    Equal(0L, world.Snapshot().StudyBreakBankMilliseconds);
}

static void BreaksWithGuard()
{
    bool blocked = false;
    using var world = new World(focusActivity: () => blocked);
    world.ReopenForStudy();
    world.Clock.GoTo(LocalStudyTime(2026, 12, 16, 23, 20));
    var minute = TimeSpan.FromMinutes(1);
    const long ms = 60_000;
    string id = world.Ok(new StartStudySession(GuardEnabled: true)
    {
        Breaks = new StudyBreakSettings(StudyMinutes: 30, BreakMinutes: 15)
    }).EntityId!;
    world.Clock.Pass(30 * minute);
    True(world.Snapshot().ActiveFocus!.StudyBreak!.IsResting);
    blocked = true;
    world.Clock.Pass(12 * minute);
    Equal(false, world.Snapshot().ActiveFocus!.GuardPaused);
    Equal(0L, world.Snapshot().StudyTimer!.TodayMilliseconds);
    world.Clock.Pass(6 * minute);
    True(world.Snapshot().ActiveFocus!.GuardPaused);
    blocked = false;
    world.Snapshot();
    world.Clock.Pass(8 * minute);
    Equal(8 * ms, world.Snapshot().StudyTimer!.TodayMilliseconds);
    world.Ok(new StopFocus(id));
    Equal(38 * ms, world.Snapshot().LastFocus!.ElapsedMilliseconds);
    Equal(8 * ms, world.Snapshot().StudyTimer!.TodayMilliseconds);
}

static void SaveStudyEarly()
{
    using var world = new World(unified: true);
    world.ReopenForStudy();
    var minute = TimeSpan.FromMinutes(1);
    const long ms = 60_000;
    string subject = world.Ok(new SaveStudySubject("Physics")).EntityId!;
    string task = world.Ok(new SaveStudyTask("Practice", subject, StudyRules.LocalDay(world.Clock.UtcNow), 180)).EntityId!;
    world.Ok(new ConfigureStudyBreaks(new(StudyBreakMode.Accumulate)));
    string id = world.Ok(new StartStudySession(180) { StudyTaskId = task }).EntityId!;
    world.Clock.Pass(72 * minute);
    world.Ok(new BeginStudyBreak(id));
    world.Clock.Pass(6 * minute);
    world.Ok(new SaveFocus(id), "save-early");
    world.Ok(new SaveFocus(id), "save-early");
    world.Ok(new SaveFocus(id), "save-early-retry");

    CitySnapshot result = world.Snapshot();
    Equal(null, result.ActiveFocus);
    Equal(true, result.LastFocus!.SavedEarly);
    Equal(72 * ms, result.LastFocus.ElapsedMilliseconds);
    Equal(108 * ms, result.LastFocus.RemainingMilliseconds);
    Equal(72L, result.CompletedFocusMinutes);
    var expected = new StudySessionSummary(180, 6 * ms, 9 * ms, new Coins(Silver: 1));
    Equal(expected, result.LastFocus.TimerSummary);
    Equal(0L, result.StudyBreakBankMilliseconds);
    Equal(expected.RewardCoins, world.Engine.GetHistory().Single(row => row.EventType == "focus_completed").Delta);

    world.Reopen();
    StudyEntry entry = world.Engine.GetStudyDashboard().History.Single();
    Equal(task, entry.TaskId);
    Equal(72 * ms, entry.ElapsedMilliseconds);
    Equal(expected, entry.TimerSummary);
    world.Ok(new UpdateStudyEntry(id, subject, task, "Finished the first exercises"));
    Equal(expected, world.Engine.GetStudyDashboard().History.Single().TimerSummary);

    id = world.Ok(new StartStudySession(180)).EntityId!;
    world.Clock.Pass(20 * minute);
    world.Ok(new SaveFocus(id));
    Equal(default(Coins), world.Snapshot().LastFocus!.RewardCoins);
    Equal(92L, world.Snapshot().CompletedFocusMinutes);

    id = world.Ok(new StartStudySession(1)).EntityId!;
    world.Clock.Pass(minute);
    world.Ok(new SaveFocus(id));
    Equal(false, world.Snapshot().LastFocus!.SavedEarly);
}

static void WaitForStudyResume()
{
    var minute = TimeSpan.FromMinutes(1);
    const long ms = 60_000;
    foreach (StudyBreakMode mode in Enum.GetValues<StudyBreakMode>())
    {
        bool blocked = false;
        using var world = new World(focusActivity: () => blocked);
        world.Ok(new ConfigureStudyBreaks(new(mode, StudyMinutes: 1, BreakMinutes: 1, WaitForResume: true)));
        world.Reopen();
        Equal(true, world.Snapshot().BreakSettings!.WaitForResume);
        string id = world.Ok(new StartStudySession(3, GuardEnabled: true)).EntityId!;
        world.Clock.Pass(minute);
        if (mode == StudyBreakMode.Accumulate)
            world.Ok(new BeginStudyBreak(id));

        CitySnapshot rest = world.Snapshot();
        Equal(true, rest.ActiveFocus!.StudyBreak!.IsResting);
        world.Clock.Pass(3 * minute);
        CitySnapshot waiting = world.Snapshot();
        Equal(false, waiting.ActiveFocus!.StudyBreak!.IsResting);
        Equal(true, waiting.ActiveFocus.StudyBreak.AwaitingResume);
        Equal(ms, waiting.ActiveFocus.ElapsedMilliseconds);
        Equal(2 * ms, waiting.ActiveFocus.RemainingMilliseconds);
        Equal(0L, waiting.StudyBreakBankMilliseconds);
        Equal("study_break_unavailable", world.Engine.Execute(new BeginStudyBreak(id)).Code);

        blocked = true;
        world.Ok(new EndStudyBreak(id));
        True(world.Snapshot().ActiveFocus!.GuardPaused);
        world.Clock.Pass(2 * minute);
        Equal(ms, world.Snapshot().ActiveFocus!.ElapsedMilliseconds);
        blocked = false;
        world.Snapshot();
        world.Clock.Pass(TimeSpan.FromSeconds(20));
        world.Ok(new SaveFocus(id));
        FocusView finished = world.Snapshot().LastFocus!;
        Equal(80_000L, finished.ElapsedMilliseconds);
        Equal(ms, finished.TimerSummary!.BreakMilliseconds);
        Equal(0L, finished.TimerSummary.BreakBalanceMilliseconds);
    }
}

static void ScheduledStudyBreaks()
{
    using var world = new World();
    var settings = new StudyBreakSettings(StudyMinutes: 1, BreakMinutes: 1, WaitForResume: true);
    world.Ok(new StartStudySession(3) { Breaks = settings });
    world.Clock.Pass(TimeSpan.FromSeconds(45));
    ScheduledCitySnapshot before = world.Engine.GetScheduledSnapshot();
    Equal<TimeSpan?>(TimeSpan.FromSeconds(5), before.WakeAfter);
    CitySnapshot projectedStudy = before.Project(world.Clock.UtcNow.AddSeconds(5), world.Clock.AwakeTime.Add(TimeSpan.FromSeconds(5)));
    Equal(50_000L, projectedStudy.ActiveFocus!.ElapsedMilliseconds);
    Equal(10_000L, projectedStudy.ActiveFocus.StudyBreak!.UntilNextMilliseconds);

    world.Clock.Pass(TimeSpan.FromSeconds(15));
    ScheduledCitySnapshot resting = world.Engine.GetScheduledSnapshot();
    Equal<TimeSpan?>(TimeSpan.FromSeconds(50), resting.WakeAfter);
    CitySnapshot projectedRest = resting.Project(world.Clock.UtcNow.AddSeconds(30), world.Clock.AwakeTime.Add(TimeSpan.FromSeconds(30)));
    Equal(60_000L, projectedRest.ActiveFocus!.ElapsedMilliseconds);
    Equal(30_000L, projectedRest.ActiveFocus.StudyBreak!.RemainingMilliseconds);
    world.Clock.Pass(TimeSpan.FromMinutes(2));
    ScheduledCitySnapshot waiting = world.Engine.GetScheduledSnapshot();
    True(waiting.City.ActiveFocus!.StudyBreak!.AwaitingResume);
    CitySnapshot projectedWait = waiting.Project(world.Clock.UtcNow.AddMinutes(30), world.Clock.AwakeTime.Add(TimeSpan.FromMinutes(30)));
    Equal(60_000L, projectedWait.ActiveFocus!.ElapsedMilliseconds);

    world.Ok(new SaveFocus(waiting.City.ActiveFocus.Id));
    string id = world.Ok(new StartStudySession(5)
    {
        Breaks = settings with { Mode = StudyBreakMode.Accumulate, BreakMinutes = 2 }
    }).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(1));
    world.Ok(new BeginStudyBreak(id));
    ScheduledCitySnapshot bankRest = world.Engine.GetScheduledSnapshot();
    Equal<TimeSpan?>(TimeSpan.FromSeconds(15), bankRest.WakeAfter);
    CitySnapshot projectedBank = bankRest.Project(world.Clock.UtcNow.AddSeconds(10), world.Clock.AwakeTime.Add(TimeSpan.FromSeconds(10)));
    Equal(110_000L, projectedBank.StudyBreakBankMilliseconds);
    Equal(110_000L, projectedBank.ActiveFocus!.StudyBreak!.RemainingMilliseconds);
    Equal(60_000L, projectedBank.ActiveFocus.ElapsedMilliseconds);
}

static void StudyPlanning()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 14, 8));
    world.Earn(30);
    world.Ok(new StartStudySession(10));
    world.Clock.Pass(TimeSpan.FromMinutes(2));
    world.Ok(new CancelFocus(world.Snapshot().ActiveFocus!.Id));
    world.ReopenForStudy(simulateVersionOne: true);

    StudyDashboard data = world.Engine.GetStudyDashboard();
    Equal(StudySource.Imported, data.History.Single().Source);
    Equal(null, data.History.Single().SubjectId);
    Equal(30L, data.WeekMinutes);
    Equal(1d, data.LastSevenDays!.Subjects.Single(subject => subject.SubjectId is null).Share);
    Equal(1_800_000L, data.YearDays[^1].ElapsedMilliseconds);
    Equal(0L, data.Streak.TodayMinutes);
    Equal(new Coins(1), world.Snapshot().Wallet);
    string subject = world.Ok(new SaveStudySubject("Algorithms")).EntityId!;
    Equal("study_subject_duplicate", world.Engine.Execute(new SaveStudySubject("algorithms")).Code);
    string taskId = world.Ok(new SaveStudyTask("Dynamic programming", subject, data.Today.AddDays(4), 600)).EntityId!;
    StudyTaskProgress plan = world.Engine.GetStudyDashboard().Tasks.Single();
    Equal(120, plan.TodayMinutes);
    Equal(120, plan.TomorrowMinutes);

    world.Ok(new StartStudySession(180) { StudyTaskId = taskId });
    world.Clock.Pass(TimeSpan.FromMinutes(180));
    Equal(FocusStatus.Completed, world.Snapshot().LastFocus!.Status);
    data = world.Engine.GetStudyDashboard(1);
    Equal(true, data.HasMoreHistory);
    Equal(taskId, data.History.Single().TaskId);
    Equal(subject, data.History.Single().SubjectId);
    plan = data.Tasks.Single();
    Equal(180L, plan.Minutes);
    Equal(0, plan.RemainingTodayMinutes);
    Equal(105, plan.TomorrowMinutes);
    Equal(210L, data.WeekMinutes);

    world.Ok(new UpdateStudyEntry(data.History.Single().Id, subject, taskId, "Continue at problem 4"));
    world.Ok(new SetWeeklyStudyTarget(300));
    world.Ok(new SetStudyTaskDone(taskId, true));
    world.Reopen();
    data = world.Engine.GetStudyDashboard();
    Equal(2, data.History.Count);
    Equal("Continue at problem 4", data.History.First().Note);
    Equal(300, data.WeeklyTargetMinutes);
    Equal(1, data.TasksCompletedThisWeek);
    Equal(null, data.Tasks.Single().TodayMinutes);
    Equal("study_task_unavailable", world.Engine.Execute(new StartStudySession(30) { StudyTaskId = taskId }).Code);
    world.Ok(new SetStudyTaskDone(taskId, false));

    world.Clock.GoTo(LocalStudyTime(2026, 12, 15, 8));
    data = world.Engine.GetStudyDashboard();
    Equal(105, data.Tasks.Single().TodayMinutes);
    Equal(105, data.Tasks.Single().RemainingTodayMinutes);
    Equal(0, data.TasksCompletedThisWeek);
}

static void StudyTimerCategories()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 14, 8));
    world.ReopenForStudy();
    string math = world.Ok(new SaveStudySubject("Math")).EntityId!;
    string english = world.Ok(new SaveStudySubject("English")).EntityId!;
    string goal = world.Ok(new SaveStudyTask("Problem set", math, new DateOnly(2026, 12, 17), 120)).EntityId!;

    Equal("study_subject_unavailable", world.Engine.Execute(new StartStudySession(30) { StudySubjectId = "missing" }).Code);
    Equal("study_category_unavailable", world.Engine.Execute(new StartStudySession(30)
        { StudySubjectId = english, StudyTaskId = goal }).Code);
    Equal(null, world.Snapshot().ActiveFocus);

    world.Ok(new StartStudySession(30) { StudySubjectId = english });
    world.Clock.Pass(TimeSpan.FromMinutes(30));
    Equal(english, world.Snapshot().LastFocus!.StudySubjectId);
    world.Ok(new StartStudySession { StudySubjectId = math, StudyTaskId = goal });
    FocusView active = world.Snapshot().ActiveFocus!;
    Equal(math, active.StudySubjectId);
    Equal(goal, active.StudyTaskId);
    world.Clock.Pass(TimeSpan.FromMinutes(30));
    world.Ok(new StopFocus(active.Id));
    world.Reopen();

    StudyDashboard dashboard = world.Engine.GetStudyDashboard();
    Equal(60L, dashboard.WeekMinutes);
    Equal(30L, dashboard.Tasks.Single().Minutes);
    Equal(30L, dashboard.WeekSubjects.Single(row => row.SubjectId == english).Minutes);
    Equal(30L, dashboard.WeekSubjects.Single(row => row.SubjectId == math).Minutes);
    Equal(goal, dashboard.History.Single(entry => entry.SubjectId == math).TaskId);
    Equal(null, dashboard.History.Single(entry => entry.SubjectId == english).TaskId);
}

static void StudyStreakRewards()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 15, 23, 30));
    world.ReopenForStudy();
    DateOnly firstDay = new(2026, 12, 16);
    // No weekly goal is reachable here, so no freeze can save the streak.
    world.Ok(new SetWeeklyStudyTarget(StudyRules.MaximumWeeklyMinutes));
    world.Ok(new LogStudy(firstDay.AddDays(-2), 90, null, null, null));
    Equal("study_session_time", world.Engine.Execute(new LogStudy(firstDay, 60, null, null, null)).Code);
    world.Ok(new StartStudySession(40));
    world.Clock.Pass(TimeSpan.FromMinutes(40));
    Equal(new Coins(1), world.Snapshot().Wallet);
    StudyDashboard data = world.Engine.GetStudyDashboard();
    Equal(firstDay, data.History.First().Day);
    Equal(2_400_000L, data.TodayPeriod!.ElapsedMilliseconds);
    Equal(40L, data.Streak.TodayMinutes);
    Equal(0, data.Streak.Current);

    // Manual time shows in the history and statistics, but never completes a streak day or pays coins.
    var log = new LogStudy(firstDay, 20, null, null, null);
    string id = world.Ok(log, "today-completion").EntityId!;
    world.Reopen();
    Equal(id, world.Ok(log, "today-completion").EntityId);
    data = world.Engine.GetStudyDashboard();
    Equal(3_600_000L, data.TodayPeriod!.ElapsedMilliseconds);
    Equal(40L, data.Streak.TodayMinutes);
    Equal(false, data.Streak.QualifiedToday);
    Equal(new Coins(1), world.Snapshot().Wallet);
    Equal(null, world.Snapshot().LastStudyAward);

    Coins StudyTimer(int minutes)
    {
        Coins before = world.Snapshot().Wallet;
        world.Ok(new StartStudySession(minutes));
        world.Clock.Pass(TimeSpan.FromMinutes(minutes));
        Equal(null, world.Snapshot().ActiveFocus);
        return world.Snapshot().Wallet - before;
    }

    Equal(new Coins(1), StudyTimer(20));
    Equal(true, world.Engine.GetStudyDashboard().Streak.QualifiedToday);
    Equal(1, world.Snapshot().LastStudyAward!.Days);

    for (int day = 1; day <= 13; day++)
    {
        world.Clock.Pass(TimeSpan.FromDays(1), awake: false);
        Equal(day, world.Engine.GetStudyDashboard().Streak.Current);
        world.Ok(new LogStudy(StudyRules.LocalDay(world.Clock.UtcNow), 60, null, null, null));
        Equal(day, world.Engine.GetStudyDashboard().Streak.Current);
        StudyTimer(60);
    }
    Equal(14, world.Engine.GetStudyDashboard().Streak.Best);
    Equal(14, world.Snapshot().LastStudyAward!.Days);
    Equal(14, world.Snapshot().StudyTimer!.CurrentStreak);
    Equal(14, world.Snapshot().StudyTimer!.HighestMilestone);
    HistoryEntry[] awards = world.Engine.GetHistory(limit: 200).Where(entry => entry.EventType == "study_streak_reward").ToArray();
    Equal(7, awards.Length);
    Equal(new Coins(4, 3, 4), awards.Aggregate(default(Coins), (sum, entry) => sum + entry.Delta));

    world.Clock.Pass(TimeSpan.FromDays(2), awake: false);
    DateOnly today = StudyRules.LocalDay(world.Clock.UtcNow);
    world.Ok(new LogStudy(today.AddDays(-1), 60, null, null, null));
    Equal(0, world.Engine.GetStudyDashboard().Streak.Current);
    Equal(0, world.Snapshot().StudyTimer!.CurrentStreak);
    Equal(14, world.Snapshot().StudyTimer!.HighestMilestone);
    world.Ok(new LogStudy(today, 60, null, null, null));
    Equal(0, world.Engine.GetStudyDashboard().Streak.Current);
    StudyTimer(60);
    Equal(1, world.Engine.GetStudyDashboard().Streak.Current);
    Equal(14, world.Engine.GetStudyDashboard().Streak.Best);
    Equal(7, world.Engine.GetHistory(limit: 200).Count(entry => entry.EventType == "study_streak_reward"));
}

static void ManualLogMigration()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 16, 12));
    world.ReopenForStudy();
    DateOnly today = new(2026, 12, 16);
    world.Ok(new LogStudy(today, 90, null, null, null));
    world.Ok(new StartStudySession(30));
    world.Clock.Pass(TimeSpan.FromMinutes(30));
    Coins wallet = world.Snapshot().Wallet;
    world.Engine.Dispose();

    // Version 5 counted a manual entry for the same day toward the streak.
    using (var db = new SqliteConnection($"Data Source={world.Options.DatabasePath};Pooling=False"))
    {
        db.Open();
        using SqliteCommand sql = db.CreateCommand();
        sql.CommandText = """
            UPDATE study_session SET streak_eligible = 1 WHERE source = 1;
            UPDATE study_day_totals SET streak_ms = 120 * 60000;
            PRAGMA user_version = 5;
            """;
        sql.ExecuteNonQuery();
    }
    world.Reopen();
    StudyDashboard data = world.Engine.GetStudyDashboard();
    Equal(30L, data.Streak.TodayMinutes);
    Equal(false, data.Streak.QualifiedToday);
    Equal(120L * 60_000, data.TodayPeriod!.ElapsedMilliseconds);
    Equal(wallet, world.Snapshot().Wallet);
    using (var db = new SqliteConnection($"Data Source={world.Options.DatabasePath};Mode=ReadOnly;Pooling=False"))
    {
        db.Open();
        using SqliteCommand sql = db.CreateCommand();
        sql.CommandText = "PRAGMA user_version;";
        Equal(6L, (long)sql.ExecuteScalar()!);
    }
}

static void SaveBackup()
{
    using var world = new World(unified: true);
    world.ReopenForStudy();
    string id = world.Ok(new StartStudySession(30)).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(31));
    world.Snapshot();
    CitySnapshot before = world.Snapshot();

    string folder = Directory.CreateTempSubdirectory("PitoRealm-backup-").FullName;
    try
    {
        string copy = Path.Combine(folder, "nested", "city-copy.db");
        world.Engine.Backup(copy);
        // The running engine keeps the save and its lock.
        Equal(before.Wallet, world.Snapshot().Wallet);
        bool refused = false;
        try { world.Engine.Backup(copy); }
        catch (IOException) { refused = true; }
        Equal(true, refused);

        using (var restored = new PitoRealmEngine(world.Options with { DatabasePath = copy }, world.Clock))
        {
            CitySnapshot city = restored.GetSnapshot();
            Equal(before.Wallet, city.Wallet);
            Equal(before.World!.Era, city.World!.Era);
        }
        world.Ok(new SaveFocus(id));
    }
    finally
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }
}

static void ShortSessionsDiscarded()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 16, 12));
    world.ReopenForStudy();
    Coins wallet = world.Snapshot().Wallet;
    long completed = world.Snapshot().CompletedFocusMinutes;

    string id = world.Ok(new StartStudySession(30)).EntityId!;
    world.Clock.Pass(TimeSpan.FromSeconds(59));
    world.Ok(new SaveFocus(id), "short-save");
    world.Ok(new SaveFocus(id), "short-save");
    world.Ok(new SaveFocus(id), "short-save-retry");
    CitySnapshot result = world.Snapshot();
    Equal(null, result.ActiveFocus);
    Equal(FocusStatus.Cancelled, result.LastFocus!.Status);
    Equal(59_000L, result.LastFocus.ElapsedMilliseconds);
    Equal(wallet, result.Wallet);
    Equal(completed, result.CompletedFocusMinutes);
    Equal(0, world.Engine.GetStudyDashboard().History.Count);
    Equal(0L, result.StudyTimer!.TodayMilliseconds);

    string stopwatch = world.Ok(new StartStudySession(null)).EntityId!;
    world.Clock.Pass(TimeSpan.FromSeconds(30));
    world.Ok(new StopFocus(stopwatch));
    Equal(0, world.Engine.GetStudyDashboard().History.Count);

    // One full minute is a session.
    stopwatch = world.Ok(new StartStudySession(null)).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(1));
    world.Ok(new StopFocus(stopwatch));
    Equal(FocusStatus.Completed, world.Snapshot().LastFocus!.Status);
    Equal(60_000L, world.Engine.GetStudyDashboard().History.Single().ElapsedMilliseconds);
}

static void AwayPause()
{
    TimeSpan? away = null;
    using var world = new World(unified: true, awayFor: () => away);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 16, 12));
    world.ReopenForStudy();
    var minute = TimeSpan.FromMinutes(1);
    const long ms = 60_000;

    // Without the option, being away changes nothing.
    string plain = world.Ok(new StartStudySession(null)).EntityId!;
    world.Clock.Pass(10 * minute);
    away = 6 * minute;
    Equal(false, world.Snapshot().ActiveFocus!.GuardPaused);
    Equal(10 * ms, world.Snapshot().ActiveFocus!.ElapsedMilliseconds);
    world.Ok(new StopFocus(plain));
    away = null;

    string id = world.Ok(new StartStudySession(null) { PauseWhenAway = true }).EntityId!;
    world.Clock.Pass(20 * minute);
    Equal(true, world.Snapshot().ActiveFocus!.PausesWhenAway);
    Equal(20 * ms, world.Snapshot().ActiveFocus!.ElapsedMilliseconds);

    // Input stopped 5 minutes ago: the pause starts then, so those minutes come off the timer.
    away = 5 * minute;
    FocusView paused = world.Snapshot().ActiveFocus!;
    Equal(true, paused.GuardPaused);
    Equal(true, paused.AwayPaused);
    Equal(15 * ms, paused.ElapsedMilliseconds);
    world.Clock.Pass(10 * minute);
    away = 15 * minute;
    Equal(15 * ms, world.Snapshot().ActiveFocus!.ElapsedMilliseconds);

    // Input is back: study resumes from now.
    away = null;
    Equal(false, world.Snapshot().ActiveFocus!.GuardPaused);
    world.Clock.Pass(3 * minute);
    Equal(18 * ms, world.Snapshot().ActiveFocus!.ElapsedMilliseconds);

    // An away pause never reaches back before the last resume, and survives a restart.
    away = 20 * minute;
    Equal(15 * ms, world.Snapshot().ActiveFocus!.ElapsedMilliseconds);
    world.Reopen();
    Equal(FocusStatus.Interrupted, world.Snapshot().LastFocus!.Status);
    Equal(15 * ms, world.Snapshot().LastFocus!.ElapsedMilliseconds);

    id = world.Ok(new StartStudySession(null) { PauseWhenAway = true }).EntityId!;
    away = null;
    world.Clock.Pass(20 * minute);
    world.Ok(new StopFocus(id));
    Equal(20 * ms, world.Engine.GetStudyDashboard().History.First().ElapsedMilliseconds);
}

static void StreakFreezes()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 14, 9)); // a Monday
    world.ReopenForStudy();
    world.Ok(new SetWeeklyStudyTarget(120));
    StudyStreak Streak() => world.Engine.GetStudyDashboard().Streak;
    void Study(int minutes)
    {
        world.Ok(new StartStudySession(minutes));
        world.Clock.Pass(TimeSpan.FromMinutes(minutes));
        Equal(null, world.Snapshot().ActiveFocus);
    }
    void NextDay(int days = 1) => world.Clock.Pass(TimeSpan.FromDays(days) - TimeSpan.FromMinutes(60), awake: false);

    // Manual time never earns a freeze.
    world.Ok(new LogStudy(new(2026, 12, 14), 600, null, null, null));
    Study(60);
    Equal(0, Streak().FreezeCards);
    Equal(60L, Streak().WeekTimerMinutes);
    NextDay();
    Study(60);
    Equal(1, Streak().FreezeCards);
    Equal(true, Streak().FreezeEarnedThisWeek);
    Equal(1, world.Engine.GetHistory(limit: 100).Count(entry => entry.EventType == "study_streak_freeze_earned"));
    NextDay();
    Study(60);
    Equal(1, Streak().FreezeCards);
    Equal(3, Streak().Current);

    // One missed day: the freeze keeps the streak but the day does not count.
    NextDay(2);
    Equal(3, Streak().Current);
    Equal(0, Streak().FreezeCards);
    Equal(1, Streak().FrozenDays);
    Study(60);
    Equal(4, Streak().Current);
    Equal(1, world.Engine.GetHistory(limit: 100).Count(entry => entry.EventType == "study_streak_freeze_used"));
    world.Reopen();
    Equal(4, Streak().Current);
    Equal(0, Streak().FreezeCards);

    // The next week earns another freeze; holding is capped at two.
    for (int day = 0; day < 14; day++)
    {
        NextDay();
        Study(60);
    }
    Equal(2, Streak().FreezeCards);
    Equal(18, Streak().Current);

    // Two missed days need both freezes; three missed days break the streak and keep the freezes.
    NextDay(3);
    Equal(18, Streak().Current);
    Equal(0, Streak().FreezeCards);
    Study(60);
    Equal(19, Streak().Current);
    NextDay();
    Study(60);
    Equal(20, Streak().Current);
    for (int day = 0; day < 7; day++)
    {
        NextDay();
        Study(60);
    }
    int held = Streak().FreezeCards;
    True(held >= 1);
    NextDay(held + 2);
    Equal(0, Streak().Current);
    Equal(held, Streak().FreezeCards);
    Study(60);
    Equal(1, Streak().Current);
    Equal(held, Streak().FreezeCards);
}

static void StreakRebuildAndBonus()
{
    using var world = new World(unified: true);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 16, 9));
    world.ReopenForStudy();
    world.Ok(new SetWeeklyStudyTarget(StudyRules.MaximumWeeklyMinutes));
    Equal(new Coins(1), StudyRules.RebuildReward(new Coins(1)));
    Equal(new Coins(1), StudyRules.RebuildReward(new Coins(2)));
    Equal(new Coins(1), StudyRules.RebuildReward(new Coins(Silver: 1)));
    Equal(new Coins(0, 2, 0), StudyRules.RebuildReward(new Coins(Gold: 1)));
    Equal(new Coins(0, 2, 3), StudyRules.RebuildReward(new Coins(Gold: 7)));

    HistoryEntry[] Events(string type) => world.Engine.GetHistory(limit: 500).Where(entry => entry.EventType == type).ToArray();
    void Day(int minutes = 60)
    {
        world.Ok(new StartStudySession(minutes));
        world.Clock.Pass(TimeSpan.FromMinutes(minutes));
        Equal(null, world.Snapshot().ActiveFocus);
        world.Clock.Pass(TimeSpan.FromDays(1) - TimeSpan.FromMinutes(minutes), awake: false);
    }

    for (int day = 0; day < 3; day++)
        Day();
    Equal(3, Events("study_streak_reward").Length);
    // Break, then rebuild: day 1 and 2 pay again at half value, once.
    world.Clock.Pass(TimeSpan.FromDays(2), awake: false);
    Day();
    Day();
    StudyAward rebuilt = world.Snapshot().LastStudyAward!;
    Equal(StudyAwardKind.Rebuild, rebuilt.Kind);
    Equal(2, rebuilt.Days);
    Equal(new Coins(1), rebuilt.Reward);
    Equal(2, Events("study_streak_rebuild").Length);
    // A second session the same day pays nothing more.
    world.Ok(new StartStudySession(30));
    world.Clock.Pass(TimeSpan.FromMinutes(30));
    Equal(2, Events("study_streak_rebuild").Length);
    // Within 30 days, rebuilding the same milestones pays nothing.
    world.Clock.Pass(TimeSpan.FromDays(2), awake: false);
    Day();
    Day();
    Equal(2, Events("study_streak_rebuild").Length);
    // After 30 days it pays again.
    world.Clock.Pass(TimeSpan.FromDays(30), awake: false);
    Day();
    Equal(3, Events("study_streak_rebuild").Length);

    // A fresh unbroken run past day 90 pays 1 silver each 7 days and 1 gold each 30 days.
    for (int day = 1; day < 90; day++)
        Day();
    Equal(12, Events("study_streak_reward").Length);
    Equal(0, Events("study_streak_bonus").Length);
    for (int day = 0; day < 30; day++)
        Day();
    HistoryEntry[] bonuses = Events("study_streak_bonus");
    Equal(5, bonuses.Length);
    Equal(new Coins(0, 4, 1), bonuses.Aggregate(default(Coins), (sum, entry) => sum + entry.Delta));
    Equal(StudyAwardKind.Bonus, world.Snapshot().LastStudyAward!.Kind);
    Equal(120, world.Snapshot().LastStudyAward!.Days);
}

static void StudyTimerDailyProgress()
{
    bool blocked = false;
    using var world = new World(unified: true, focusActivity: () => blocked);
    world.Clock.GoTo(LocalStudyTime(2026, 12, 16, 12));
    world.ReopenForStudy();
    const long minute = 60_000;
    long Today() => world.Snapshot().StudyTimer!.TodayMilliseconds;

    world.Ok(new StartStudySession(180));
    world.Clock.Pass(TimeSpan.FromMinutes(180));
    Equal(180 * minute, Today());
    string stopwatch = world.Ok(new StartStudySession(null)).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(180) - TimeSpan.FromMilliseconds(1));
    Equal(360 * minute - 1, Today());
    world.Clock.Pass(TimeSpan.FromMilliseconds(1));
    Equal(360 * minute, Today());
    world.Ok(new StopFocus(stopwatch));
    world.Reopen();
    Equal(360 * minute, Today());

    string cancelled = world.Ok(new StartStudySession(30)).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(15));
    Equal(375 * minute, Today());
    world.Ok(new CancelFocus(cancelled));
    Equal(360 * minute, Today());

    world.Clock.GoTo(LocalStudyTime(2026, 12, 16, 23));
    stopwatch = world.Ok(new StartStudySession(null, GuardEnabled: true)).EntityId!;
    world.Clock.Pass(TimeSpan.FromMinutes(41));
    blocked = true;
    Equal(401 * minute, Today());
    world.Clock.Pass(TimeSpan.FromMinutes(19));
    Equal(0L, Today());
    Equal(1, world.Snapshot().StudyTimer!.CurrentStreak);
    blocked = false;
    Equal(0L, Today());
    world.Clock.Pass(TimeSpan.FromMinutes(45));
    Equal(45 * minute, Today());
    world.Ok(new StopFocus(stopwatch));
    world.Reopen();
    Equal(45 * minute, Today());
    Equal(86 * minute, world.Snapshot().LastFocus!.ElapsedMilliseconds);
    world.Ok(new LogStudy(new DateOnly(2026, 12, 17), 15, null, null, null));
    Equal(60 * minute, Today());

    world.Clock.GoTo(LocalStudyTime(2026, 12, 17, 23, 45));
    world.Ok(new StartStudySession(30));
    world.Clock.Pass(TimeSpan.FromMinutes(16));
    Equal(minute, Today());
    world.Clock.Pass(TimeSpan.FromMinutes(14));
    Equal(15 * minute, Today());

    world.Clock.GoTo(LocalStudyTime(2026, 12, 19, 12));
    DateOnly today = new(2026, 12, 19);
    world.Ok(new LogStudy(today, 13, null, null, null));
    world.Ok(new StartStudySession(null));
    world.Clock.Pass(TimeSpan.FromMinutes(17) - TimeSpan.FromSeconds(1));
    AssertLiveMilestone(30);
    world.Clock.Pass(TimeSpan.FromMinutes(30));
    AssertLiveMilestone(60);

    void AssertLiveMilestone(int minutes)
    {
        ScheduledCitySnapshot sample = world.Engine.GetScheduledSnapshot();
        Equal(minutes * minute - 1_000, sample.City.StudyTimer!.TodayMilliseconds);
        CitySnapshot projected = sample.Project(sample.City.Now.AddSeconds(1), sample.AwakeAt.Add(TimeSpan.FromSeconds(1)));
        Equal(minutes * minute, projected.StudyTimer!.TodayMilliseconds);
        Equal((minutes - 13) * minute, projected.ActiveFocus!.ElapsedMilliseconds);
        Equal(13L, world.Engine.GetStudyDashboard().WeekDays.Single(day => day.Day == today).Minutes);
    }
}

static DateTimeOffset LocalStudyTime(int year, int month, int day, int hour, int minute = 0) =>
    new(TimeZoneInfo.ConvertTimeToUtc(new DateTime(year, month, day, hour, minute, 0)), TimeSpan.Zero);

static void Placement()
{
    using var world = new World();
    Equal(DistrictStatus.Planned, world.District(1).Status);
    Equal("item_locked", world.Engine.Execute(new PurchaseBuilding("home_tin_shack", 1, 0)).Code);
    world.Earn(30);
    world.Earn(30);
    var first = Task.Run(() => world.Engine.Execute(new PurchaseBuilding("home_tin_shack", 1, 0), "buy-1"));
    var second = Task.Run(() => world.Engine.Execute(new PurchaseBuilding("home_plank_hut", 1, 0), "buy-2"));
    Task.WaitAll(first, second);
    Equal(1, new[] { first.Result, second.Result }.Count(result => result.Success));
    Equal("lot_occupied", new[] { first.Result, second.Result }.Single(result => !result.Success).Code);
    Equal(new Coins(1), world.Snapshot().Wallet);
    Equal(1, world.District(1).OccupiedHouseholds);
    Equal(259_200_000L, world.District(1).ReserveMilliseconds);
    world.Ok(new BuyUtilityPack(1));
    world.Earn(30);
    Equal("reserve_limit", world.Engine.Execute(new BuyUtilityPack(1)).Code);
    Equal(new Coins(1), world.Snapshot().Wallet);
    True(world.District(1).ReserveMilliseconds <= 518_400_000L);
}

static void Landmarks()
{
    using var world = new World();
    foreach (var _ in Enumerable.Range(0, 10))
        world.Earn(180);
    foreach (var _ in Enumerable.Range(0, 14))
        world.Earn(60);
    world.Earn(30);
    world.Ok(new PurchaseBuilding("home_tin_shack", 1, 0));
    Equal("capacity_exceeded", world.Engine.Execute(new PurchaseBuilding("landmark_dawn", 1, 1)).Code);
    string grid = world.Ok(new PurchaseBuilding("utility_substation", 1)).EntityId!;
    string landmark = world.Ok(new PurchaseBuilding("landmark_dawn", 1, 1)).EntityId!;
    Equal(new Coins(Silver: 11), world.Snapshot().Wallet);
    string entitlement = world.Snapshot().Blueprints.Single().Id;
    Equal("capacity_in_use", world.Engine.Execute(new DemolishBuilding(grid)).Code);
    Equal("blueprint_already_placed", world.Engine.Execute(new PlaceBlueprint(entitlement, 1, 1)).Code);
    world.Earn(30);
    world.Ok(new MoveBuilding(landmark, 2));
    Equal(2, world.District(1).Buildings.Single(building => building.Id == landmark).Lot);
    world.Ok(new DemolishBuilding(landmark));
    string station = world.Ok(new PurchaseBuilding("civic_central_station", 1, 5)).EntityId!;
    True(world.District(1).Buildings.Any(building => building.Id == station));
    Equal("blueprint_already_owned", world.Engine.Execute(new PurchaseBuilding("landmark_dawn", 1, 1)).Code);
    world.Ok(new DemolishBuilding(station));
    world.Earn(30);
    world.Earn(30);
    world.Ok(new PlaceBlueprint(entitlement, 1, 1));
    Equal(default(Coins), world.Snapshot().Wallet);
    Equal(1, world.Snapshot().Blueprints.Count);
    True(world.District(1).Buildings.Any(building => building.EntitlementId == entitlement));
    world.Earn(30);
    True(world.District(1).Buildings.Single(building => building.CatalogId == "landmark_dawn").HighlightUntil > world.Clock.UtcNow);
}

static void AutomaticTopUp()
{
    using var world = new World();
    world.Earn(30);
    world.Ok(new PurchaseBuilding("home_tin_shack", 1, 0));
    world.Ok(new SetAutoTopUp(true));
    world.Clock.Pass(TimeSpan.FromHours(71.5), awake: false);
    world.Earn(30);
    Equal(default(Coins), world.Snapshot().Wallet);
    Equal(259_200_000L, world.District(1).ReserveMilliseconds);
    Equal(0, world.Engine.GetHistory().Count(entry => entry.EventType == "utilities_lost"));
    Equal(1, world.Engine.GetHistory().Count(entry => entry.EventType == "utility_pack"));

    world.Clock.Pass(TimeSpan.FromHours(72), awake: false);
    world.Reopen();
    True(!world.District(1).HasPower);
    Equal(1, world.Engine.GetHistory().Count(entry => entry.EventType == "utility_pack"));
}

static void AutomaticTopUpPriority()
{
    using var world = new World();
    for (int attempt = 0; attempt < 4; attempt++)
        world.Earn(60);
    for (int attempt = 0; attempt < 7; attempt++)
        world.Earn(30);
    world.Ok(new OpenDistrict(2));
    world.Ok(new PurchaseBuilding("home_tin_shack", 2, 0));
    DateTimeOffset secondDeadline = world.District(2).ReserveUntil!.Value;
    world.Clock.Pass(TimeSpan.FromHours(10), awake: false);
    world.Ok(new PurchaseBuilding("home_tin_shack", 1, 0));
    DateTimeOffset firstDeadline = world.District(1).ReserveUntil!.Value;
    True(secondDeadline < firstDeadline);
    world.Ok(new SetAutoTopUp(true));
    Equal(new Coins(1, 4), world.Snapshot().Wallet);

    // Both districts are within 24 hours of running dry; K2 runs out first despite its larger ID.
    world.Clock.GoTo(secondDeadline.AddHours(-2));
    world.Earn(60);
    Equal(new Coins(0, 5), world.Snapshot().Wallet);
    Equal(secondDeadline.AddHours(72), world.District(2).ReserveUntil);
    Equal(firstDeadline, world.District(1).ReserveUntil);
    HistoryEntry pack = world.Engine.GetHistory().Single(entry => entry.EventType == "utility_pack");
    Equal(2, pack.Data.GetProperty("districtId").GetInt32());
    True(pack.Data.GetProperty("automatic").GetBoolean());
}

static void DecayAndRecovery()
{
    using var world = new World();
    world.Earn(30);
    string house = world.Ok(new PurchaseBuilding("home_tin_shack", 1, 0)).EntityId!;
    DateTimeOffset outAt = world.Clock.UtcNow.AddHours(72);
    world.Clock.Pass(TimeSpan.FromHours(72 + 48), awake: false);
    world.Reopen();
    Equal(outAt, world.District(1).OutageSince);
    Equal(Condition.Damaged, world.Building(1, house).Condition);
    world.Clock.Pass(TimeSpan.FromHours(120), awake: false);
    world.Reopen();
    world.Snapshot();
    Equal(DistrictStatus.Dormant, world.District(1).Status);
    Equal(Condition.Ruined, world.Building(1, house).Condition);
    Equal(Condition.Intact, world.Building(1, "K1/basic_power").Condition);
    Equal(2, world.Engine.GetHistory().Count(item => item.EventType == "outage_decay"));
    Equal("utilities_required", world.Engine.Execute(new RepairBuilding(house)).Code);

    for (int attempt = 0; attempt < 3; attempt++)
        world.Earn(30);
    world.Ok(new BuyUtilityPack(1));
    Equal(DistrictStatus.Recovering, world.District(1).Status);
    world.Ok(new RepairBuilding(house));
    Equal(DistrictStatus.Active, world.District(1).Status);
    Equal(default(Coins), world.Snapshot().Wallet);
    Equal(120L, world.Snapshot().CompletedFocusMinutes);
    long reserve = world.District(1).ReserveMilliseconds;
    world.Ok(new DemolishBuilding(house));
    world.Clock.Pass(TimeSpan.FromDays(1), awake: false);
    Equal(reserve, world.District(1).ReserveMilliseconds);
    world.Ok(new ResumeDistrict(1));
    world.Earn(30);
    world.Ok(new PurchaseBuilding("home_plank_hut", 1, 0));
    Equal(reserve - 1_800_000, world.District(1).ReserveMilliseconds);
}

static void RecoveryWindow()
{
    using var world = new World();
    world.Earn(30);
    world.Ok(new PurchaseBuilding("home_tin_shack", 1, 0));
    world.Clock.Pass(TimeSpan.FromHours(72 + 168), awake: false);
    world.Reopen();
    Equal(DistrictStatus.Dormant, world.District(1).Status);
    for (int attempt = 0; attempt < 3; attempt++)
        world.Earn(30);

    world.Ok(new BuyUtilityPack(1));
    Equal(DistrictStatus.Recovering, world.District(1).Status);
    world.Clock.Pass(TimeSpan.FromHours(72), awake: false);
    Equal(DistrictStatus.Dormant, world.District(1).Status);
    Equal("no_held_reserve", world.Engine.Execute(new ResumeDistrict(1)).Code);

    world.Ok(new BuyUtilityPack(1));
    world.Ok(new BuyUtilityPack(1));
    Equal(518_400_000L, world.District(1).ReserveMilliseconds);
    world.Clock.Pass(TimeSpan.FromHours(72), awake: false);
    Equal(DistrictStatus.Dormant, world.District(1).Status);
    Equal(259_200_000L, world.District(1).ReserveMilliseconds);
    world.Ok(new ResumeDistrict(1));
    Equal(DistrictStatus.Recovering, world.District(1).Status);
    Equal(default(Coins), world.Snapshot().Wallet);
    Equal(1, world.Engine.GetHistory(limit: 500).Count(entry => entry.EventType == "district_activated"));
}

static void OutageWeakensDefense()
{
    using var world = new World("pito-demo");
    for (int attempt = 0; attempt < 4; attempt++)
        world.Earn(60);
    for (int attempt = 0; attempt < 7; attempt++)
        world.Earn(30);
    world.Ok(new PurchaseBuilding("home_tin_shack", 1, 0));
    world.Ok(new OpenDistrict(2));
    world.Ok(new PurchaseBuilding("home_tin_shack", 2, 0));
    DateTimeOffset start = world.Clock.UtcNow;
    world.Ok(new PurchaseBuilding("home_tin_shack", 2, 1));
    world.Ok(new PurchaseBuilding("police_post", 2));
    Equal(2, world.District(2).PolicePoints);

    world.Clock.GoTo(start.AddHours(70));
    IncidentView warning = world.Engine.GetSnapshot(interaction: true).PendingIncident!;
    Equal("LOCAL_VANDAL", warning.RuleId);
    Equal(0, world.Snapshot().Forecast!.DamagedCount);

    // The reserve runs out after the warning was published: the post still loses one point.
    world.Clock.GoTo(world.District(2).ReserveUntil!.Value);
    True(!world.District(2).HasPower);
    Equal(1, world.District(2).PolicePoints);
    Equal(1, world.Snapshot().Forecast!.DamagedCount);

    world.Clock.GoTo(warning.ResolvesAt);
    world.Reopen();
    IncidentView result = world.Snapshot().LastIncident!;
    Equal(1, result.DefensePoints);
    Equal(1, result.DamagedIds.Count);
}

static void BarracksKeepSupplies()
{
    using var world = SecondDistrict("army-4", out DateTimeOffset start);
    string post = world.Ok(new PurchaseBuilding("guard_outpost", 2)).EntityId!;
    Equal(post, world.Ok(new PurchaseBuilding("guard_barracks", 2)).EntityId);
    world.Ok(new BuySupplies(2, 2));
    Equal(3, world.District(2).ArmyPoints);

    world.Clock.GoTo(start.AddHours(69));
    IncidentView warning = world.Engine.GetSnapshot(interaction: true).PendingIncident!;
    Equal("OUTER_PROBE", warning.RuleId);
    IncidentForecast forecast = world.Snapshot().Forecast!;
    Equal(3, forecast.DefensePoints);
    Equal(0, forecast.DamagedCount);
    True(!forecast.UsesSupply);

    world.Clock.GoTo(warning.ResolvesAt);
    world.Reopen();
    Equal(2, world.District(2).Supplies);
    IncidentView result = world.Snapshot().LastIncident!;
    True(!result.UsedSupply);
    Equal(0, result.DamagedIds.Count);
}

static void PoliceIncident()
{
    using var world = SecondDistrict("pito-demo", out DateTimeOffset start);
    world.Clock.GoTo(start.AddHours(70));
    True(world.Snapshot().PendingIncident is null);
    IncidentView warning = world.Engine.GetSnapshot(interaction: true).PendingIncident!;
    Equal("LOCAL_VANDAL", warning.RuleId);
    Equal(start.AddHours(94), warning.ResolvesAt);
    world.Ok(new PurchaseBuilding("guard_outpost", 2));
    Equal(1, world.Snapshot().Forecast!.DamagedCount);
    world.Clock.GoTo(warning.ResolvesAt);
    world.Reopen();
    Equal(1, world.Snapshot().LastIncident!.DamagedIds.Count);
    Equal(Condition.Damaged, world.Building(2, warning.TargetIds.Single()).Condition);
    world.Reopen();
    Equal(1, world.Engine.GetHistory().Count(item => item.EventType == "incident_finished"));
    True(world.Snapshot().PendingIncident is null);
}

static void ArmyIncident()
{
    using var world = SecondDistrict("army-4", out DateTimeOffset start);
    world.Ok(new PurchaseBuilding("police_post", 2));
    world.Ok(new PurchaseBuilding("guard_outpost", 2));
    world.Ok(new BuySupplies(2, 2));
    world.Clock.GoTo(start.AddHours(69));
    IncidentView warning = world.Engine.GetSnapshot(interaction: true).PendingIncident!;
    Equal("OUTER_PROBE", warning.RuleId);
    IncidentForecast forecast = world.Snapshot().Forecast!;
    True(forecast.UsesSupply);
    Equal(0, forecast.DamagedCount);
    world.Clock.GoTo(warning.ResolvesAt);
    world.Reopen();
    Equal(1, world.District(2).Supplies);
    Equal(0, world.Snapshot().LastIncident!.DamagedIds.Count);
    world.Reopen();
    Equal(1, world.District(2).Supplies);
}

static void ServiceIncident()
{
    using var world = SecondDistrict("army-6", out DateTimeOffset start);
    for (int attempt = 0; attempt < 10; attempt++)
        world.Earn(60);
    for (int attempt = 0; attempt < 12; attempt++)
        world.Earn(30);
    world.Ok(new OpenDistrict(3));
    world.Ok(new PurchaseBuilding("home_tin_shack", 3, 0));
    world.Ok(new BuyUtilityPack(3));
    world.Clock.GoTo(start.AddHours(85));
    IncidentView warning = world.Engine.GetSnapshot(interaction: true).PendingIncident!;
    Equal("OUTER_WAVE", warning.RuleId);
    True(warning.TargetIds.Any(id => id.Contains("/basic_", StringComparison.Ordinal)));
    world.Clock.GoTo(warning.ResolvesAt);
    world.Reopen();
    DistrictView view = world.District(warning.DistrictId);
    True(!view.HasPower || !view.HasWater);
    DateTimeOffset? reserveUntil = view.ReserveUntil;
    Coins wallet = world.Snapshot().Wallet;
    Coins spent = default;
    foreach (string target in world.Snapshot().LastIncident!.DamagedIds.Where(id => id.Contains("/basic_", StringComparison.Ordinal)))
    {
        // A source repairs during the outage, and a replay with the same operation ID charges once.
        world.Ok(new RepairBuilding(target), $"repair-{target}");
        world.Ok(new RepairBuilding(target), $"repair-{target}");
        spent += new Coins(1);
    }
    True(world.District(warning.DistrictId).HasPower && world.District(warning.DistrictId).HasWater);
    Equal(wallet - spent, world.Snapshot().Wallet);
    Equal(reserveUntil, world.District(warning.DistrictId).ReserveUntil);
}

static void CapacityDamage()
{
    // Seed chosen so the wave in K2 targets the substation and one home, not a power or water source.
    using var world = CapacityWorld("capacity-61", out _);
    world.Clock.GoTo(world.Snapshot().NextNoticeAt!.Value);
    IncidentView warning = world.Engine.GetSnapshot(interaction: true).PendingIncident!;
    string station = world.District(2).Buildings.Single(building => building.CatalogId == "utility_substation").Id;
    Equal("OUTER_WAVE", warning.RuleId);
    Equal(2, warning.DistrictId);
    True(warning.TargetIds.Contains(station));
    True(!warning.TargetIds.Any(id => id.Contains("/basic_", StringComparison.Ordinal)));

    world.Clock.GoTo(warning.ResolvesAt);
    world.Reopen();
    DistrictView district = world.District(2);
    Equal(Condition.Damaged, district.Buildings.Single(building => building.Id == station).Condition);
    Equal(6, district.PurchasedCapacity);
    Equal(4, district.OperatingCapacity);
    True(district.HasPower && district.HasWater);
    string[] homes = district.Buildings.Where(building => building.CatalogId == "home_tin_shack")
        .Select(building => building.Id).Order(StringComparer.Ordinal).ToArray();
    string[] disconnected = district.Buildings.Where(building => building.Load > 0 && !building.Operational)
        .Select(building => building.Id).Order(StringComparer.Ordinal).ToArray();
    Equal(string.Join(",", homes[^2..]), string.Join(",", disconnected));

    world.Earn(30);
    world.Ok(new RepairBuilding(station));
    district = world.District(2);
    Equal(6, district.OperatingCapacity);
    True(district.Buildings.Where(building => building.Load > 0).All(building => building.Operational));
}

static World CapacityWorld(string seed, out DateTimeOffset activated)
{
    var world = new World(seed);
    try
    {
        for (int attempt = 0; attempt < 5; attempt++)
            world.Earn(60);
        for (int attempt = 0; attempt < 20; attempt++)
            world.Earn(30);
        world.Ok(new PurchaseBuilding("home_tin_shack", 1, 0));
        world.Ok(new OpenDistrict(2));
        world.Ok(new PurchaseBuilding("utility_substation", 2));
        activated = world.Clock.UtcNow;
        for (int lot = 0; lot < 6; lot++)
            world.Ok(new PurchaseBuilding("home_tin_shack", 2, lot));
        world.Ok(new BuyUtilityPack(2));
        world.Ok(new OpenDistrict(3));
        world.Ok(new PurchaseBuilding("home_tin_shack", 3, 0));
        return world;
    }
    catch
    {
        world.Dispose();
        throw;
    }
}

static void BridgeProtocol()
{
    using var world = new World();
    JsonElement Ask(string line)
    {
        using JsonDocument response = JsonDocument.Parse(JsonBridge.Handle(world.Engine, line));
        return response.RootElement.Clone();
    }

    JsonElement catalog = Ask("﻿{\"id\":\"bom\",\"method\":\"catalog\"}");
    Equal("bom", catalog.GetProperty("id").GetString());
    True(catalog.GetProperty("ok").GetBoolean());

    JsonElement invalid = Ask("{\"id\":\"bad\",\"method\":\"command\",\"operationId\":\"x\",\"command\":{\"type\":\"startFocus\",\"minutes\":\"abc\"}}");
    Equal("bad", invalid.GetProperty("id").GetString());
    True(!invalid.GetProperty("ok").GetBoolean());
    Equal("invalid_request", invalid.GetProperty("error").GetProperty("code").GetString());

    JsonElement missing = Ask("{\"id\":\"no-op\",\"method\":\"command\",\"command\":{\"type\":\"startFocus\",\"minutes\":30}}");
    Equal("no-op", missing.GetProperty("id").GetString());
    True(!missing.GetProperty("ok").GetBoolean());

    JsonElement notObject = Ask("[1,2]");
    Equal(JsonValueKind.Null, notObject.GetProperty("id").ValueKind);
    True(!notObject.GetProperty("ok").GetBoolean());

    JsonElement start = Ask("{\"id\":\"start\",\"method\":\"command\",\"operationId\":\"start-1\",\"command\":{\"type\":\"startFocus\",\"minutes\":30}}");
    True(start.GetProperty("result").GetProperty("success").GetBoolean());

    // The discriminator may come last, and a rejected purchase is still a valid request.
    JsonElement locked = Ask("{\"id\":\"buy\",\"method\":\"command\",\"operationId\":\"buy-1\",\"command\":{\"catalogId\":\"home_tin_shack\",\"districtId\":1,\"lot\":0,\"type\":\"purchaseBuilding\"}}");
    True(locked.GetProperty("ok").GetBoolean());
    True(!locked.GetProperty("result").GetProperty("success").GetBoolean());
    Equal("item_locked", locked.GetProperty("result").GetProperty("code").GetString());

    JsonElement ledger = Ask("{\"id\":\"ledger\",\"method\":\"history\",\"limit\":1}");
    Equal(1, ledger.GetProperty("result").GetArrayLength());
    Equal("focus_started", ledger.GetProperty("result")[0].GetProperty("eventType").GetString());
}

static World SecondDistrict(string seed, out DateTimeOffset activated)
{
    var world = new World(seed);
    try
    {
        for (int attempt = 0; attempt < 4; attempt++)
            world.Earn(60);
        for (int attempt = 0; attempt < 13; attempt++)
            world.Earn(30);
        world.Ok(new PurchaseBuilding("home_tin_shack", 1, 0));
        world.Ok(new OpenDistrict(2));
        world.Ok(new PurchaseBuilding("home_tin_shack", 2, 0));
        activated = world.Clock.UtcNow;
        world.Ok(new PurchaseBuilding("home_tin_shack", 2, 1));
        world.Ok(new BuyUtilityPack(2));
        return world;
    }
    catch
    {
        world.Dispose();
        throw;
    }
}

static void Budgets()
{
    (int[][] Week, bool Brick, Coins Day7, Coins Day14, Coins Day28)[] models =
    [
        ([[30], [], [30], [], [30], [], []], false, new(), new(1), new(2)),
        ([[30], [30], [30], [30], [30], [], []], false, new(2), new(5), new(10)),
        ([[60], [], [60], [], [60], [], []], true, new(1, 1), new(2, 3), new(0, 8)),
        ([[30], [60], [30], [], [30], [], []], false, new(Silver: 1), new(1, 2), new(2, 4)),
        ([[30, 180], [30], [], [30], [], [30], []], false, new(1, 0, 1), new(3, 0, 2), new(6, 0, 4))
    ];

    foreach (var model in models)
    {
        using var world = new World();
        DateTimeOffset dayOne = world.Clock.UtcNow.AddHours(5);
        for (int day = 1; day <= 28; day++)
        {
            DateTimeOffset deadline = dayOne.AddDays(day - 1);
            int[] sessions = model.Week[(day - 1) % 7];
            world.Clock.GoTo(deadline.AddMinutes(-sessions.Sum()));
            foreach (int minutes in sessions)
                world.Earn(minutes);
            if (day == 1)
                world.Ok(new PurchaseBuilding(model.Brick ? "home_brick" : "home_tin_shack", 1, 0));
            if (day > 1 && (day - 1) % 3 == 0)
            {
                DateTimeOffset until = world.District(1).ReserveUntil!.Value;
                Equal(deadline, until);
                if (world.Snapshot().Wallet.Copper == 0)
                    world.Ok(new ConvertCoins(Currency.Silver, Currency.Copper, 1));
                world.Ok(new BuyUtilityPack(1));
            }
            if (day == 7)
                Equal(model.Day7, world.Snapshot().Wallet);
            if (day == 14)
                Equal(model.Day14, world.Snapshot().Wallet);
            if (day == 28)
                Equal(model.Day28, world.Snapshot().Wallet);
        }
        True(world.District(1).HasPower);
    }
}

static void FoodTown(World town, int residents, Era era = Era.Primitive)
{
    RewriteWorldSave(town, root =>
    {
        root["wallet"] = new JsonObject { ["copper"] = 200, ["silver"] = 30, ["gold"] = 12 };
        root["world"]!["era"] = era.ToString();
    });
    int lots = (residents + 1) / 2;
    for (int i = 0; i < lots; i++)
    {
        town.Ok(new BuyLand(i));
        town.Ok(new PurchaseBuilding("camp_shelter", 1, i));
    }
    if (residents > 0) town.Ok(new RecruitResidents(residents));
    RewriteWorldSave(town, root =>
    {
        root["world"]!["food"]!["units"] = 0;
        root["world"]!["energyUnitTicks"] = 100_000L * TimeSpan.TicksPerHour;
        root["nextNotice"] = town.Clock.UtcNow.AddYears(1);
    });
}

static void FoodTimers()
{
    using var town = new World(unified: true);
    FoodTown(town, 11);
    town.Ok(new BuyFoodPack(1, Era.Primitive));
    Equal(288m, town.Snapshot().World!.Food.Stored);
    town.Engine.Dispose();
    town.Clock.Pass(TimeSpan.FromHours(72));
    town.Reopen();
    WorldView W() => town.Snapshot().World!;
    Equal(11, W().Population);
    Equal(TimeSpan.FromHours(5), W().Food.Remaining);
    True(W().Food.Hungry);
    var scheduled = town.Engine.GetScheduledSnapshot();
    town.Clock.Pass(TimeSpan.FromHours(3));
    Equal(TimeSpan.FromHours(2), scheduled.Project(town.Clock.UtcNow, town.Clock.AwakeTime).World!.Food.Remaining);
    Equal(TimeSpan.FromHours(2), W().Food.Remaining);
    town.Engine.Dispose();
    town.Clock.Pass(TimeSpan.FromDays(1));
    town.Reopen();
    Equal(TimeSpan.FromHours(2), W().Food.Remaining);
    town.Engine.PauseHunger(true);
    town.Clock.Pass(TimeSpan.FromDays(1));
    town.Engine.PauseHunger(false);
    town.Clock.Pass(TimeSpan.FromHours(8), awake: false);
    Equal(TimeSpan.FromHours(2), W().Food.Remaining);
    town.Clock.Pass(TimeSpan.FromHours(2) - TimeSpan.FromTicks(1));
    Equal(11, W().Population);
    town.Clock.Pass(TimeSpan.FromTicks(1));
    Equal(9, W().Population);
    Equal(TimeSpan.FromHours(5), W().Food.Remaining);
    town.Clock.Pass(TimeSpan.FromHours(5));
    Equal(8, W().Population);
    town.Reopen();
    Equal(3, W().Food.Losses);
    Equal(2, town.Engine.GetHistory().Count(h => h.EventType == "food_shortage_loss"));
    town.Clock.Pass(TimeSpan.FromHours(4));
    town.Ok(new BuyFoodPack(1, Era.Primitive));
    Equal(TimeSpan.FromHours(5), W().Food.Remaining);
    True(!W().Food.Hungry);
    town.Clock.Pass(TimeSpan.FromHours(37));
    Equal(TimeSpan.FromHours(4), W().Food.Remaining);
}

static void FoodPopulation()
{
    using var town = new World(unified: true);
    FoodTown(town, 0, Era.Future);
    for (int i = 0; i < 6; i++) town.Ok(new BuyLand(i));
    town.Ok(new PurchaseBuilding("future_arcology", 1, 0));
    town.Ok(new PurchaseBuilding("future_arcology", 1, 3));
    town.Ok(new RecruitResidents(25, "camp_gatherer"));
    town.Ok(new RecruitResidents(5, "future_colonist"));
    RewriteWorldSave(town, root => root["world"]!["food"]!["units"] = 0);
    town.Engine.Dispose();
    using (var host = new PitoRealmEngine(town.Options with { CountHungerTime = false }, town.Clock))
    {
        town.Clock.Pass(TimeSpan.FromHours(24));
        var w = host.GetSnapshot().World!;
        True(w.Residents.Count < w.Population);
        Equal(30, w.Population);
        Equal(36m, w.Food.Demand);
        Equal(3, w.Food.AtRisk);
        True(!w.Food.Counting);
        Equal(TimeSpan.FromHours(5), w.Food.Remaining);
    }
    town.Reopen();
    town.Clock.Pass(TimeSpan.FromHours(5));
    var after = town.Snapshot().World!;
    Equal(27, after.Population);
    Equal(22, after.ResidentCounts["camp_gatherer"]);
    Equal(5, after.ResidentCounts["future_colonist"]);
    Equal(33m, after.Food.Demand);
    Equal(27, after.Garage.Drivers.Count);
}

static void NoticeGate()
{
    using var town = new World(unified: true);
    FoodTown(town, 2);
    town.Ok(new BuyLand(1));
    town.Ok(new PurchaseBuilding("camp_forage", 1, 1));
    RewriteWorldSave(town, root =>
    {
        root["nextNotice"] = town.Clock.UtcNow.AddDays(14);
        root["world"]!["noticeAfterMinutes"] = 28 * 60;
    });
    town.Clock.Pass(TimeSpan.FromDays(15), awake: false);
    var pending = town.Snapshot().World!;
    True(pending.Event is null);
    Equal(28L * 60, pending.NoticeStudyMinutesRemaining);
    for (int i = 0; i < 9; i++) town.Earn(180);
    True(town.Snapshot().World!.Event is null);
    Equal(60L, town.Snapshot().World!.NoticeStudyMinutesRemaining);
    town.Earn(60);
    True(town.Snapshot().World!.Event?.Stage == WorldEventStage.Warning);
}

static void FoodStorage()
{
    using var town = new World(unified: true);
    FoodTown(town, 0, Era.Stone);
    var quote = new BuyFoodPack(1, Era.Stone);
    Equal("food_quote_changed", town.Engine.Execute(new BuyFoodPack(1, Era.Primitive)).Code);
    Equal("invalid_amount", town.Engine.Execute(new BuyFoodPack(int.MaxValue, Era.Stone)).Code);
    Equal("food_storage_limit", town.Engine.Execute(new BuyFoodPack(2, Era.Stone)).Code);
    var wallet = town.Snapshot().Wallet;
    Parallel.For(0, 8, _ => town.Ok(quote, "market"));
    Equal(wallet - new Coins(1), town.Snapshot().Wallet);
    Equal("operation_conflict", town.Engine.Execute(new BuyFoodPack(2, Era.Stone), "market").Code);
    for (int i = 0; i < 3; i++) town.Ok(new BuyLand(i));
    string farm = town.Ok(new PurchaseBuilding("camp_forage",1,0)).EntityId!;
    string basket = town.Ok(new PurchaseBuilding("camp_basket",1,1)).EntityId!;
    Equal("upgrade_unavailable", town.Engine.Execute(new UpgradeBuilding(farm,"stone_cellar")).Code);
    town.Ok(new UpgradeBuilding(farm, "stone_garden"));
    town.Ok(new UpgradeBuilding(basket, "stone_cellar"));
    FoodView Food() => town.Snapshot().World!.Food;
    Equal(0, Food().Production);
    Equal(12, Food().Potential);
    Equal(1728, Food().Capacity);
    town.Clock.Pass(TimeSpan.FromHours(48));
    Equal(576m, Food().Stored);
    town.Ok(new RecruitResidents(2, "camp_gatherer"));
    Equal(1152m, Food().Stored);
    Equal(2m, Food().Demand);
    town.Clock.Pass(TimeSpan.FromHours(2), awake: false);
    town.Reopen();
    Equal(1172m, Food().Stored);
    town.Clock.Pass(TimeSpan.FromHours(64), awake: false);
    Equal(1728m, Food().Stored);
    town.Ok(quote);
    Equal(2304m, Food().Stored);
    Equal("food_storage_limit", town.Engine.Execute(new DemolishBuilding(basket)).Code);
    RewriteWorldSave(town, root =>
    {
        root["districts"]![0]!["buildings"]![0]!["condition"] = "severe";
        root["districts"]![0]!["buildings"]![1]!["condition"] = "critical";
    });
    Equal(4, Food().Production);
    Equal(0, Food().Capacity);
    Equal(1728m, Food().Overflow);
    Equal(0, Food().MaxPacks);
    town.Clock.Pass(TimeSpan.FromHours(1));
    Equal(2304m, Food().Stored);
    town.Ok(new RepairBuilding(basket));
    Equal(1728, Food().Capacity);
    town.Ok(new PurchaseBuilding("stone_cellar",1,2));
    Equal(3456, Food().Capacity);
    Equal(2304m, Food().Stored);
    town.Ok(new DemolishBuilding(basket));
    Equal(1728, Food().Capacity);
}

static void FoodRecovery()
{
    using var town = new World(unified: true);
    FoodTown(town, 11, Era.Stone);
    town.Ok(new BuyLand(6));
    town.Ok(new PurchaseBuilding("stone_garden",1,6));
    town.Ok(new BuyLand(7));
    town.Ok(new PurchaseBuilding("stone_cellar",1,7));
    Equal(13.2m, town.Snapshot().World!.Food.Demand);
    town.Clock.Pass(TimeSpan.FromHours(10));
    var after = town.Snapshot().World!;
    Equal(9, after.Population);
    Equal(10.8m, after.Food.Demand);
    Equal(6m, after.Food.Stored);
    Equal(1, after.Food.Rounds);
    using var check = new World(unified: true);
    FoodTown(check, 1);
    check.Clock.Pass(TimeSpan.FromHours(3));
    Equal(TimeSpan.FromHours(2), check.Snapshot().World!.Food.Remaining);
    RewriteWorldSave(check, root => root["world"]!["food"]!["units"] = 5 * TimeSpan.TicksPerHour);
    check.Clock.Pass(TimeSpan.FromMinutes(30));
    Equal(TimeSpan.FromHours(2), check.Snapshot().World!.Food.Remaining);
    Equal("food_required", check.Engine.Execute(new RecruitResidents()).Code);
    RewriteWorldSave(check, root => root["world"]!["food"]!["units"] = 20 * TimeSpan.TicksPerHour - 1);
    Equal("food_required", check.Engine.Execute(new RecruitResidents()).Code);
    RewriteWorldSave(check, root => root["world"]!["food"]!["units"] = 20 * TimeSpan.TicksPerHour);
    check.Ok(new RecruitResidents());
    Equal(2m, check.Snapshot().World!.Food.Stored);
    check.Clock.Pass(TimeSpan.FromHours(11));
    Equal(0, check.Snapshot().World!.Population);
    Equal("food_required", check.Engine.Execute(new RecruitResidents()).Code);
    check.Ok(new BuyFoodPack(1, Era.Primitive));
    check.Ok(new RecruitResidents());
    Equal(288m, check.Snapshot().World!.Food.Stored);
}

static void FoodMigration()
{
    using var town = new World(unified:true);
    FoodTown(town, 2, Era.Stone);
    var before = town.Snapshot();
    RewriteWorldSave(town, root =>
    {
        root["rulesVersion"] = 6;
        root["world"]!.AsObject().Remove("food");
        root["world"]!["damagedVehicles"] = 2;
        root["world"]!["energyUnitTicks"] = 360L * TimeSpan.TicksPerHour;
        root["world"]!["energyAccountedAt"] = town.Clock.UtcNow.AddHours(-2);
        root["simulatedUntil"] = town.Clock.UtcNow.AddHours(-2);
    });
    var updated = town.Snapshot();
    Equal(before.Wallet, updated.Wallet);
    Equal(2, updated.World!.DamagedVehicles);
    Equal(0, updated.World.Garage.Vehicles.Count);
    Equal(576m, updated.World.Food.Stored);
    Equal((360m - 2 * 8) * 2, updated.World.FuelReserve!.StoredUnits);
    town.Clock.Pass(TimeSpan.FromHours(2), awake:false);
    town.Reopen();
    Equal(571.2m, town.Snapshot().World!.Food.Stored);
    Equal(672m, town.Snapshot().World!.FuelReserve!.StoredUnits);
}

static void Garage()
{
    using var t = new World(unified:true, drills:true);
    Equal("vehicle_locked", t.Engine.Execute(new PurchaseVehicle("modern_car")).Code);
    Equal("insufficient_coins", t.Engine.Execute(new PurchaseVehicle("camp_board")).Code);
    t.Earn(30);
    t.Ok(new PurchaseVehicle("camp_board"),"board");
    t.Ok(new PurchaseVehicle("camp_board"),"board");
    Equal("vehicle_owned",t.Engine.Execute(new PurchaseVehicle("camp_board")).Code);
    FoodTown(t, 2, Era.Future);
    Coins wallet=t.Snapshot().Wallet;
    foreach(var m in GarageRules.Models.Skip(1)) t.Ok(new PurchaseVehicle(m.Id));
    Equal(wallet-new Coins(25),t.Snapshot().Wallet);
    Equal("vehicle_display",t.Engine.Execute(new SetVehicleDisplay(["modern_car","modern_car"])).Code);
    Equal("vehicle_display",t.Engine.Execute(new SetVehicleDisplay(GarageRules.Models.Take(5).Select(m=>m.Id).ToArray())).Code);
    t.Ok(new SetVehicleDisplay(["modern_car","camp_board"]));
    t.Ok(new ConfigureVehicle("camp_board",1,DriverMode.Preferred,1));
    Equal("driver_conflict",t.Engine.Execute(new ConfigureVehicle("modern_car",2,DriverMode.Preferred,1)).Code);
    t.Ok(new ConfigureVehicle("modern_car",2,DriverMode.Preferred,1,"camp_board"));
    t.Ok(new StartWorldDrill("era_6_minor"));
    Equal("drill_active", t.Engine.Execute(new SetVehicleDisplay([])).Code);
    t.Ok(new EndWorldDrill());
    t.Reopen();
    GarageView G() => t.Snapshot().World!.Garage;
    Equal(7,G().Vehicles.Count);
    Equal("modern_car",G().DisplayOrder.First());
    Equal(1,G().Vehicles.Single(v=>v.ModelId=="modern_car").PreferredResidentId);
    Equal(DriverMode.Parked,G().Vehicles.First().Mode);
    t.Clock.Pass(TimeSpan.FromHours(5));
    Equal(1,G().Drivers.Count);
    Equal(DriverMode.Parked,G().Vehicles.Single(v=>v.ModelId=="modern_car").Mode);
    Equal(2,G().Vehicles.Single(v=>v.ModelId=="modern_car").PaletteId);
    Equal(7,G().Vehicles.Count);
    Equal(0,t.Snapshot().World!.DamagedVehicles);
}

static void WorldBridge()
{
    using var t = new World(unified:true);
    t.Earn(30);
    t.Earn(30);
    var catalog = JsonSerializer.SerializeToElement(JsonBridge.GetRules(),JsonBridge.Json);
    Equal(48,catalog.GetProperty("unified").GetProperty("catalog").GetArrayLength());
    Equal(7,catalog.GetProperty("unified").GetProperty("vehicleModels").GetArrayLength());
    Equal(4,catalog.GetProperty("conversion")[0].GetProperty("rate").GetInt32());
    Equal(3,catalog.GetProperty("conversion")[1].GetProperty("rate").GetInt32());
    foreach (var cmd in new GameCommand[] {new BuyFoodPack(1, Era.Primitive),new PurchaseVehicle("camp_board"),
        new SetVehicleDisplay(["camp_board"]),new ConfigureVehicle("camp_board",2,DriverMode.Parked)})
    {
        var request = JsonSerializer.Serialize(new {id="bridge", method="command", operationId=cmd.GetType().Name, command=cmd}, JsonBridge.Json);
        var response = JsonBridge.Handle(t.Engine,request);
        using var parsed = JsonDocument.Parse(response);
        True(parsed.RootElement.GetProperty("result").GetProperty("success").GetBoolean());
    }
    Equal(288m,t.Snapshot().World!.Food.Stored);
    Equal(1,t.Snapshot().World!.Garage.DisplayOrder.Count);
}

// A repeatable play-through, with no save edits, bonus currency or manual journal entries.
// Study for two hours a day and invest in stages, while maintaining the occupied city daily.
static void LongTermCity()
{
    using var town = new World("study-city", unified: true);
    town.Clock.GoTo(LocalStudyTime(2027, 1, 1, 10));
    town.ReopenForStudy();
    int[] days = [6, 25, 54, 96, 174, 245];
    string[] fuel = ["camp_woodpile", "stone_woodcamp", "bronze_charcoal_kiln", "medieval_oil_press"];
    int nextLot = 0;
    int day = 0;
    string farm = "", store = "", source = "";
    WorldView City() => town.Snapshot().World!;
    void Pay(Coins price)
    {
        var wallet = town.Snapshot().Wallet;
        long exchange = Math.Max(0, (price.Copper - wallet.Copper + 2) / 3);
        if (wallet.Silver < price.Silver + exchange || wallet.Gold < price.Gold)
            throw new Exception($"Day {day}, cannot pay {price} from {wallet}");
        if (exchange > 0) town.Ok(new ConvertCoins(Currency.Silver, Currency.Copper, exchange));
    }
    void Land(int count)
    {
        while (City().OwnedPlots < count)
        {
            int lot = City().OwnedPlots;
            Pay(WorldRules.LandPrice(lot));
            town.Ok(new BuyLand(lot));
        }
    }
    string Build(string id)
    {
        var item = WorldRules.Profile(id)!.Building;
        Land(nextLot + item.Lots);
        Pay(item.Price);
        string result = town.Ok(new PurchaseBuilding(id, 1, nextLot)).EntityId!;
        nextLot += item.Lots;
        return result;
    }
    void Upgrade(string id, string target)
    {
        Pay(WorldRules.Profile(target)!.Building.Price);
        town.Ok(new UpgradeBuilding(id, target));
    }
    void Refill()
    {
        var status = City();
        var goal = status.Advancement!;
        int pack = WorldRules.UtilityPackUnits(status.Era);
        int target = Math.Max(72 * goal.Draw, pack * (status.Era >= Era.Industrial ? 3 : 1));
        for (decimal stock = goal.Stored; stock < target; stock += pack)
        {
            Pay(WorldRules.UtilityPackPrice);
            town.Ok(new BuyUtilityPack(1));
        }
    }
    for (day = 1; day <= days[^1]; day++)
    {
        if (day > 1) town.Clock.Pass(TimeSpan.FromHours(22), awake: false);
        town.Ok(new StartStudySession(120));
        town.Clock.Pass(TimeSpan.FromHours(2));
        var snapshot = town.Snapshot();
        Equal(120L * day, snapshot.CompletedFocusMinutes);
        Equal(new Coins(Silver: 2), snapshot.LastFocus!.RewardCoins);
        if (day == 1) Equal(22, snapshot.World!.Advancement!.GoldRemaining);
        foreach (var b in snapshot.Districts[0].Buildings.Where(b => b.Condition != Condition.Intact))
        {
            Pay(WorldRules.RepairPrice(b.Condition));
            town.Ok(new RepairBuilding(b.Id));
        }
        var era = WorldRules.For(City().Era);
        int index = (int)era.Era;
        if (day != days[index])
        {
            if (City().Population > 0) Refill();
            continue;
        }
        var food = FoodRules.For(era.Era);
        if (index == 0)
        {
            source = Build(fuel[0]);
            farm = Build(food.FarmId);
            store = Build(food.StoreId);
            Build("camp_cave");
        }
        else
        {
            Upgrade(farm, food.FarmId);
            Upgrade(store, food.StoreId);
        }
        var model = GarageRules.Models[index];
        Pay(new(model.CopperCost));
        town.Ok(new PurchaseVehicle(model.Id));
        foreach (var req in era.Requirements)
        {
            int built = City().Requirements.Single(r => r.CatalogId == req.CatalogId).Built;
            for (int i = built; i < req.Count; i++) Build(req.CatalogId);
        }
        if (era.Era == Era.Bronze) Build("bronze_hall");
        if (era.Era == Era.Medieval) Build("medieval_hall");
        if (era.Era == Era.Industrial) Build("industrial_plant");
        var target = CityGoals.Targets[index];
        Land(target.Plots);
        int people = target.Population - City().Population;
        Pay(new(people));
        town.Ok(new RecruitResidents(people));
        Refill();
        True(City().Food.Draw <= 0);
        True(City().Advancement!.Ready);
        Pay(era.AdvancePrice);
        town.Ok(new AdvanceEra());
        if (index < 3) Upgrade(source, fuel[index + 1]);
        if (era.Era == Era.Medieval) Build("industrial_plant");
        if (era.Era == Era.Industrial) Build("modern_grid");
    }
    Pay(new(GarageRules.Models[^1].CopperCost));
    town.Ok(new PurchaseVehicle(GarageRules.Models[^1].Id));
    town.Reopen();
    Equal(Era.Future, City().Era);
    Equal(7, City().Garage.Vehicles.Count);
    Equal(0, City().Food.Losses);
    // 155 streak days past day 90 add 5 gold and 22 silver of recurring bonuses.
    Equal(8L, town.Snapshot().Wallet.Gold);
}

static void EraProgression()
{
    using var world = new World(unified: true);
    Equal(1, world.Snapshot().Districts.Count);
    Equal(Era.Primitive, world.Snapshot().World!.Era);
    Equal("plot_not_owned", world.Engine.Execute(new PurchaseBuilding("camp_shelter", 1, 0)).Code);
    Equal("era_locked", world.Engine.Execute(new PurchaseBuilding("future_spire", 1, 0)).Code);
    Equal("plot_unavailable", world.Engine.Execute(new BuyLand(1)).Code);
    Equal("era_requirements", world.Engine.Execute(new AdvanceEra()).Code);
    for (int i = 0; i < 540; i++)
        world.Earn(30);
    for (int i = 0; i < 265; i++)
        world.Earn(60);
    for (int i = 0; i < 26; i++)
        world.Earn(180);

    string[] fuelSites = ["camp_woodpile", "stone_woodcamp", "bronze_charcoal_kiln", "medieval_oil_press"];
    int plot = 0;
    world.Ok(new BuyLand(plot++));
    string fuelSite = world.Ok(new PurchaseBuilding(fuelSites[0], 1, 0)).EntityId!;
    foreach (EraRule era in WorldRules.Eras.SkipLast(1))
    {
        if (era.Era is > Era.Primitive and < Era.Industrial)
        {
            string target = fuelSites[(int)era.Era];
            Equal(fuelSite, world.Ok(new UpgradeBuilding(fuelSite, target)).EntityId);
            Equal(target, world.Building(1, fuelSite).CatalogId);
            Equal(WorldRules.Profile(target)!.FuelProductionPerHour, world.Snapshot().World!.FuelReserve!.AvailableProductionPerHour);
        }
        foreach (EraRequirement requirement in era.Requirements)
        {
            for (int count = 0; count < requirement.Count; count++)
            {
                CatalogItem item = WorldRules.Profile(requirement.CatalogId)!.Building;
                int start = plot;
                for (int i = 0; i < item.Lots; i++)
                    world.Ok(new BuyLand(plot++));
                world.Ok(new PurchaseBuilding(item.Id, 1, start));
            }
        }
        string? extra = era.Era switch
        {
            Era.Primitive => "camp_cave", Era.Bronze => "bronze_hall", Era.Medieval => "medieval_hall",
            Era.Industrial => "industrial_plant", _ => null
        };
        if (extra != null)
        {
            int start = plot;
            for (int k = 0; k < WorldRules.Profile(extra)!.Building.Lots; k++) world.Ok(new BuyLand(plot++));
            world.Ok(new PurchaseBuilding(extra, 1, start));
        }
        var goal = CityGoals.Targets[(int)era.Era];
        while (plot < goal.Plots) world.Ok(new BuyLand(plot++));
        Equal("era_progress", world.Engine.Execute(new AdvanceEra()).Code);
        world.Ok(new RecruitResidents(goal.Population - world.Snapshot().World!.Population));
        CitySnapshot before = world.Snapshot();
        True(before.World!.Advancement!.Ready);
        decimal beforeStock = before.World!.PowerGrid?.StoredUnits ?? before.World.FuelReserve!.StoredUnits;
        int beforeLegacyLoad = before.Districts[0].Buildings.Single(item => item.CatalogId == "camp_shelter").Load;
        string key = $"advance-era-{era.Era}";
        world.Ok(new AdvanceEra(), key);
        world.Ok(new AdvanceEra(), key);
        CitySnapshot after = world.Snapshot();
        WorldView advanced = after.World!;
        Equal(before.Wallet - era.AdvancePrice, after.Wallet);
        Equal(era.Era + 1, advanced.Era);
        Equal(advanced.Era >= Era.Industrial, advanced.PowerGrid is not null);
        Equal(beforeStock * WorldRules.UtilityPackUnits(advanced.Era) / WorldRules.UtilityPackUnits(era.Era),
            advanced.PowerGrid?.StoredUnits ?? advanced.FuelReserve!.StoredUnits);
        int afterLegacyLoad = after.Districts[0].Buildings.Single(item => item.CatalogId == "camp_shelter").Load;
        True(afterLegacyLoad > 0 && afterLegacyLoad <= beforeLegacyLoad);
        if (advanced.Era == Era.Industrial)
        {
            Equal<FuelReserveView?>(null, advanced.FuelReserve);
            Equal(0, advanced.PowerGrid!.AvailableGenerationPerHour);
            Equal(1, world.Building(1, fuelSite).Load);
        }
    }
    world.Reopen();
    Equal(Era.Future, world.Snapshot().World!.Era);
    Equal(plot, world.Snapshot().World!.OwnedPlots);
    Equal("final_era", world.Engine.Execute(new AdvanceEra()).Code);
}

static void FuelReserve()
{
    using var world = new World(unified: true);
    for (int i = 0; i < 18; i++)
        world.Earn(30);
    for (int i = 0; i < 4; i++)
        world.Ok(new BuyLand(i));
    world.Ok(new PurchaseBuilding("camp_shelter", 1, 0));
    FuelReserveView Fuel() => world.Snapshot().World!.FuelReserve!;
    Equal(720m, Fuel().StoredUnits);
    Equal(10, Fuel().DrawPerHour);
    string site = world.Ok(new PurchaseBuilding("camp_woodpile", 1, 1)).EntityId!;
    Equal(0, Fuel().DrawPerHour);
    Equal("fuel_site_exists", world.Engine.Execute(new PurchaseBuilding("camp_woodpile", 1, 3)).Code);
    world.Ok(new PurchaseBuilding("camp_shelter", 1, 2));
    world.Ok(new RecruitResidents());
    Equal(8, Fuel().DrawPerHour);

    ScheduledCitySnapshot scheduled = world.Engine.GetScheduledSnapshot();
    world.Clock.Pass(TimeSpan.FromMinutes(90), awake: false);
    Equal(708m, scheduled.Project(world.Clock.UtcNow, world.Clock.AwakeTime).World!.FuelReserve!.StoredUnits);
    world.Reopen();
    Equal(708m, Fuel().StoredUnits);
    world.Ok(new BuyUtilityPack(1), "firewood-purchase");
    world.Ok(new BuyUtilityPack(1), "firewood-purchase");
    Equal(1428m, Fuel().StoredUnits);
    HistoryEntry pack = world.Engine.GetHistory().Single(item => item.EventType == "utility_pack");
    Equal(720, pack.Data.GetProperty("fuelUnits").GetInt32());

    DateTimeOffset oldDeadline = world.Clock.UtcNow.AddHours(5);
    RewriteWorldSave(world, save =>
    {
        save["rulesVersion"] = 5;
        save["districts"]![0]!["reserveUntil"] = oldDeadline;
        JsonArray buildings = save["districts"]![0]!["buildings"]!.AsArray();
        buildings.Remove(buildings.Single(building => building!["id"]!.GetValue<string>() == site));
        save["world"]!.AsObject().Remove("energyUnitTicks");
        save["world"]!.AsObject().Remove("energyAccountedAt");
    });
    Equal(100m, Fuel().StoredUnits);
    Equal(oldDeadline, world.District(1).ReserveUntil);
    world.Clock.GoTo(oldDeadline + WorldRules.OutageWarning);
    world.Reopen();
    Equal(0m, Fuel().StoredUnits);
    Equal(oldDeadline, world.District(1).OutageSince);
    Equal("Fuel Shortage Riot", world.Snapshot().World!.Event!.Name);
    string newSite = world.Ok(new PurchaseBuilding("camp_woodpile", 1, 1)).EntityId!;
    True(!world.District(1).HasPower && world.Building(1, newSite).Operational);
    world.Ok(new BuyUtilityPack(1));
    True(world.District(1).HasPower && world.Snapshot().World!.Event is null);
}

static void RewriteWorldSave(World world, Action<JsonObject> edit)
{
    world.Engine.Dispose();
    using (var db = new SqliteConnection(new SqliteConnectionStringBuilder
        { DataSource = world.Options.DatabasePath, Pooling = false }.ToString()))
    {
        db.Open();
        using SqliteCommand query = db.CreateCommand();
        query.CommandText = "SELECT payload FROM city_state WHERE id = 1";
        JsonObject saved = JsonNode.Parse((string)query.ExecuteScalar()!)!.AsObject();
        edit(saved);
        query.CommandText = "UPDATE city_state SET payload = $state WHERE id = 1";
        query.Parameters.AddWithValue("$state", saved.ToJsonString());
        Equal(1, query.ExecuteNonQuery());
    }
    world.Reopen();
}

static void ElectricityReserve()
{
    using var world = new World();
    for (int i = 0; i < 90; i++)
        world.Earn(30);
    for (int i = 0; i < 42; i++)
        world.Earn(60);
    for (int i = 0; i < 4; i++) world.Earn(180);
    world.Ok(new PurchaseBuilding("home_tin_shack", 1, 0));
    world.ReopenUnified();

    PowerGridView Grid() => world.Snapshot().World!.PowerGrid!;
    Equal(Era.Industrial, world.Snapshot().World!.Era);
    Equal(17 * 72m, Grid().StoredUnits);
    Equal(72 * 3_600_000L, world.District(1).ReserveMilliseconds);
    RewriteWorldSave(world, saved =>
    {
        saved["rulesVersion"] = 4;
        saved["districts"]![0]!["reserveUntil"] = world.Clock.UtcNow.AddHours(60);
        saved["world"]!.AsObject().Remove("energyUnitTicks");
        saved["world"]!.AsObject().Remove("energyAccountedAt");
    });
    decimal migratedStock = 17 * 120m;
    Equal(migratedStock, Grid().StoredUnits);
    Equal(120 * 3_600_000L, world.District(1).ReserveMilliseconds);

    for (int i = 3; i < 13; i++)
        world.Ok(new BuyLand(i));
    string coal = world.Ok(new PurchaseBuilding("industrial_plant", 1, 3)).EntityId!;
    Equal(0, Grid().DrawPerHour);
    Equal<DateTimeOffset?>(null, world.District(1).ReserveUntil);
    world.Clock.Pass(TimeSpan.FromHours(1), awake: false);
    Equal(migratedStock, Grid().StoredUnits);

    world.Ok(new PurchaseBuilding("industrial_row", 1, 5));
    string coalTwo = world.Ok(new PurchaseBuilding("industrial_plant", 1, 7)).EntityId!;
    Equal((53, 192, 51, 2), (Grid().DemandPerHour, Grid().AvailableGenerationPerHour, Grid().LocalSupplyPerHour, Grid().DrawPerHour));
    world.Ok(new PurchaseBuilding("industrial_barracks", 1, 9));
    Equal(5, Grid().DrawPerHour);
    ScheduledCitySnapshot scheduled = world.Engine.GetScheduledSnapshot();
    world.Clock.Pass(TimeSpan.FromHours(2), awake: false);
    Equal(migratedStock - 10, scheduled.Project(world.Clock.UtcNow, world.Clock.AwakeTime).World!.PowerGrid!.StoredUnits);
    world.Reopen();
    Equal(migratedStock - 10, Grid().StoredUnits);

    world.Ok(new DemolishBuilding(coal));
    world.Ok(new DemolishBuilding(coalTwo));
    world.Ok(new PurchaseBuilding("industrial_row", 1, 11));
    Equal(117, Grid().DrawPerHour);
    Equal(migratedStock - 10, Grid().StoredUnits);
    DateTimeOffset blackout = world.District(1).ReserveUntil!.Value;
    world.Clock.GoTo(blackout.AddTicks(-1));
    True(world.District(1).HasPower);
    world.Clock.GoTo(blackout + WorldRules.OutageWarning);
    world.Reopen();
    Equal(blackout, world.District(1).OutageSince);
    True(!world.District(1).HasPower);
    Equal(0m, Grid().StoredUnits);
    Equal(WorldEventKind.Riot, world.Snapshot().World!.Event!.Kind);

    Coins wallet = world.Snapshot().Wallet;
    world.Ok(new BuyUtilityPack(1), "power-purchase");
    world.Ok(new BuyUtilityPack(1), "power-purchase");
    Equal(wallet - WorldRules.UtilityPackPrice, world.Snapshot().Wallet);
    Equal((decimal)WorldRules.EnergyPackUnits, Grid().StoredUnits);
    True(world.District(1).HasPower);
    Equal<DateTimeOffset?>(null, world.District(1).OutageSince);
    Equal(WorldEventStage.Resolved, world.Snapshot().World!.LastEvent!.Stage);

    world.Ok(new SetAutoTopUp(true));
    world.Earn(60);
    Equal(WorldRules.EnergyPackUnits * 2m - 117, Grid().StoredUnits);
    world.Ok(new BuyUtilityPack(1));
    world.Ok(new BuyUtilityPack(1));
    Equal("reserve_limit", world.Engine.Execute(new BuyUtilityPack(1)).Code);
    decimal beforeMigration = Grid().StoredUnits;
    RewriteWorldSave(world, save =>
    {
        save["rulesVersion"] = 5;
        save["world"]!["energyUnitTicks"] = (long)(beforeMigration * TimeSpan.TicksPerHour / 2);
    });
    Equal(beforeMigration, Grid().StoredUnits);
}

static void ResidentRecruitment()
{
    using var world = new World(unified: true);
    Equal(0, world.Snapshot().World!.Population);
    Equal(0, world.Snapshot().World!.ResidentCapacity);
    Equal("invalid_amount", world.Engine.Execute(new RecruitResidents(0)).Code);
    Equal("resident_capacity", world.Engine.Execute(new RecruitResidents()).Code);
    world.Earn(30);
    world.Earn(30);
    world.Ok(new BuyLand(0));
    string hearth = world.Ok(new PurchaseBuilding("camp_hearth", 1, 0)).EntityId!;
    Equal(1, world.Snapshot().World!.ResidentCapacity);
    Equal(0, world.Snapshot().World!.Population);
    Equal<DateTimeOffset?>(null, world.Snapshot().NextNoticeAt);
    Equal("insufficient_coins", world.Engine.Execute(new RecruitResidents()).Code);
    Equal("resident_capacity", world.Engine.Execute(new RecruitResidents(int.MaxValue)).Code);

    world.Earn(30);
    world.Ok(new RecruitResidents(), "first-resident");
    world.Ok(new RecruitResidents(), "first-resident");
    Equal(1, world.Snapshot().World!.Population);
    Equal(1, world.Snapshot().World!.Residents.Count);
    Equal(hearth, world.Snapshot().World!.Residents[0].HomeBuildingId);
    Equal(default(Coins), world.Snapshot().Wallet);
    True(world.Snapshot().NextNoticeAt is not null);
    Equal("resident_capacity", world.Engine.Execute(new RecruitResidents()).Code);

    for (int i = 0; i < 3; i++)
        world.Earn(30);
    world.Ok(new BuyLand(1));
    string home = world.Ok(new PurchaseBuilding("camp_shelter", 1, 1)).EntityId!;
    Equal(1, world.Snapshot().World!.Population);
    Equal(3, world.Snapshot().World!.ResidentCapacity);
    world.Ok(new RecruitResidents());
    world.Reopen();
    Equal(2, world.Snapshot().World!.Population);
    Equal(2, world.Snapshot().World!.Residents.Count);
    world.Ok(new DemolishBuilding(home));
    Equal(1, world.Snapshot().World!.ResidentCapacity);
    Equal(0, world.Snapshot().World!.FreeResidentSlots);
    world.Ok(new DemolishBuilding(hearth));
    Equal(0, world.Snapshot().World!.ResidentCapacity);
    Equal(2, world.Snapshot().World!.Population);
    True(world.Snapshot().World!.Residents.All(resident => resident.HomeBuildingId is null));
}

static void ResidentMigration()
{
    using var world = new World(unified: true);
    for (int i = 0; i < 3; i++)
        world.Earn(30);
    world.Ok(new BuyLand(0));
    world.Ok(new PurchaseBuilding("camp_shelter", 1, 0));
    Coins wallet = world.Snapshot().Wallet;
    world.Engine.Dispose();

    RewriteOldSave(2, null);
    world.Reopen();
    Equal(wallet, world.Snapshot().Wallet);
    Equal(1, world.Snapshot().World!.Population);
    Equal(2, world.Snapshot().World!.ResidentCapacity);
    Equal(1, world.Snapshot().World!.CivilianLosses);
    world.Ok(new RecruitResidents(), "prior-recruitment");
    world.Reopen();
    Equal(2, world.Snapshot().World!.Population);
    Equal(1, world.Snapshot().World!.CivilianLosses);
    Equal(wallet - new Coins(1), world.Snapshot().Wallet);

    world.Engine.Dispose();
    RewriteOldSave(3, 2);
    world.Reopen();
    world.Ok(new RecruitResidents(), "prior-recruitment");
    Equal(2, world.Snapshot().World!.Population);
    Equal(2, world.Snapshot().World!.ResidentCounts["camp_gatherer"]);
    Equal(wallet - new Coins(1), world.Snapshot().Wallet);

    void RewriteOldSave(int version, int? population)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder
            { DataSource = world.Options.DatabasePath, Pooling = false }.ToString());
        db.Open();
        using SqliteCommand query = db.CreateCommand();
        query.CommandText = "SELECT payload FROM city_state WHERE id = 1";
        JsonObject saved = JsonNode.Parse((string)query.ExecuteScalar()!)!.AsObject();
        saved["rulesVersion"] = version;
        JsonObject oldWorld = saved["world"]!.AsObject();
        oldWorld.Remove("residents");
        oldWorld.Remove("nextResidentId");
        if (population is not null)
            oldWorld["population"] = population.Value;
        oldWorld["civilianLosses"] = 1;
        query.CommandText = "UPDATE city_state SET payload = $state WHERE id = 1";
        query.Parameters.AddWithValue("$state", saved.ToJsonString());
        Equal(1, query.ExecuteNonQuery());
    }
}

static void ResidentTypesAndSocialLife()
{
    using var world = new World(unified: true);
    for (int i = 0; i < 18; i++)
        world.Earn(30);
    for (int i = 0; i < 3; i++)
        world.Ok(new BuyLand(i));
    world.Ok(new PurchaseBuilding("camp_shelter", 1, 0));
    world.Ok(new PurchaseBuilding("camp_hearth", 1, 1));
    world.Ok(new PurchaseBuilding("camp_watch", 1, 2));
    Equal("resident_kind_unavailable", world.Engine.Execute(new RecruitResidents(1, "stone_carver")).Code);
    Coins before = world.Snapshot().Wallet;
    world.Ok(new RecruitResidents(1, "camp_tracker"), "buy-tracker");
    world.Ok(new RecruitResidents(1, "camp_tracker"), "buy-tracker");
    world.Ok(new RecruitResidents());
    Equal(before - new Coins(3), world.Snapshot().Wallet);
    world.Ok(new BuyLand(3));
    world.Ok(new PurchaseBuilding("camp_woodpile",1,3));
    world.Ok(new AdvanceEra());
    world.Ok(new RecruitResidents());
    world.Reopen();
    WorldView city = world.Snapshot().World!;
    Equal(3, city.Population);
    Equal("camp_tracker", city.Residents[0].KindId);
    Equal("camp_gatherer", city.Residents[1].KindId);
    Equal(1, city.ResidentCounts["stone_forager"]);
    var motions = new HashSet<ResidentActivity>();
    for (int i = 0; i < 18; i++)
    {
        DateTimeOffset at = city.ObservedAt.AddSeconds(i);
        ResidentPose a = city.Residents[0].PoseAt(at);
        ResidentPose b = city.Residents[1].PoseAt(at);
        motions.Add(a.Activity);
        if (a.Activity == ResidentActivity.Talking)
        {
            Equal(ResidentActivity.Talking, b.Activity);
            True(a.Position < b.Position && a.FacingRight && !b.FacingRight);
        }
    }
    True(motions.SetEquals(Enum.GetValues<ResidentActivity>()));
}

static void UpgradeInPlace()
{
    using var world = new World(unified: true);
    for (int i = 0; i < 24; i++)
        world.Earn(30);
    for (int i = 0; i < 3; i++) world.Earn(60);
    for (int plot = 0; plot < 4; plot++)
        world.Ok(new BuyLand(plot));
    string shelter = world.Ok(new PurchaseBuilding("camp_shelter", 1, 0)).EntityId!;
    world.Ok(new PurchaseBuilding("camp_hearth", 1, 1));
    string watch = world.Ok(new PurchaseBuilding("camp_watch", 1, 2)).EntityId!;
    string blocking = world.Ok(new PurchaseBuilding("camp_cave", 1, 3)).EntityId!;
    Equal("upgrade_unavailable", world.Engine.Execute(new UpgradeBuilding(shelter, "stone_home")).Code);
    world.Ok(new BuyLand(4));
    world.Ok(new PurchaseBuilding("camp_woodpile",1,4));
    world.Ok(new RecruitResidents(2));
    world.Ok(new AdvanceEra());
    Equal("upgrade_unavailable", world.Engine.Execute(new UpgradeBuilding(shelter, "stone_store")).Code);
    Coins wallet = world.Snapshot().Wallet;
    Equal("lot_occupied", world.Engine.Execute(new UpgradeBuilding(watch, "stone_mammoth")).Code);
    Equal(wallet, world.Snapshot().Wallet);
    world.Ok(new DemolishBuilding(blocking));
    var command = new UpgradeBuilding(watch, "stone_mammoth");
    Equal(watch, world.Engine.Execute(command, "upgrade-watch").EntityId);
    Equal(watch, world.Engine.Execute(command, "upgrade-watch").EntityId);
    world.Reopen();
    BuildingView upgraded = world.Building(1, watch);
    Equal("stone_mammoth", upgraded.CatalogId);
    Equal(2, upgraded.Lot);
    Equal(2, upgraded.Lots);
    Equal(wallet - new Coins(3, 3), world.Snapshot().Wallet);
}

static void UnifiedRaid()
{
    using var world = new World(unified: true);
    for (int i = 0; i < 70; i++)
        world.Earn(30);
    for (int i = 0; i < 5; i++)
    {
        world.Ok(new BuyLand(i));
        world.Ok(new PurchaseBuilding("camp_shelter", 1, i));
    }
    world.Ok(new RecruitResidents(3));
    for (int pack = 0; pack < 3; pack++)
        world.Ok(new BuyUtilityPack(1));
    world.Ok(new BuyLand(5));
    world.Ok(new PurchaseBuilding("camp_forage",1,5));
    for (int n = 0; n < 6; n++)
    {
        world.Clock.Pass(TimeSpan.FromDays(1), awake: false);
        world.Ok(new BuyUtilityPack(1));
        if (n % 3 != 0) world.Ok(new BuyUtilityPack(1));
    }
    world.Clock.GoTo(world.Snapshot().NextNoticeAt!.Value);
    WorldEventView warning = world.Snapshot().World!.Event!;
    Equal(WorldEventKind.Raid, warning.Kind);
    world.Ok(new BuyUtilityPack(1));
    Equal(WorldEventStage.Warning, warning.Stage);
    Equal(WorldRules.Events.Single(rule => rule.Id == warning.Id).Warning, warning.StartsAt - warning.WarnedAt);
    world.Clock.GoTo(warning.StartsAt.AddMinutes(20));
    WorldEventView action = world.Snapshot().World!.Event!;
    Equal(WorldEventStage.Active, action.Stage);
    True(action.Units.Any(unit => unit.Hostile));
    True(action.Units.Any(unit => unit.Kind == WorldUnitKind.Civilian));
    world.Clock.GoTo(warning.FirstDamageAt.AddSeconds(-1));
    world.Reopen();
    True(world.District(1).Buildings.All(building => building.Condition == Condition.Intact));
    world.Clock.GoTo(warning.FirstDamageAt);
    True(world.District(1).Buildings.Any(building => building.Condition == Condition.Damaged));
    world.Clock.GoTo(warning.FirstDamageAt + warning.Timing.DamageInterval - TimeSpan.FromSeconds(1));
    True(world.District(1).Buildings.All(building => building.Condition is Condition.Intact or Condition.Damaged));
    world.Clock.GoTo(warning.StartsAt.AddHours(4).AddSeconds(-1));
    True(world.District(1).Buildings.All(building => building.Condition != Condition.Ruined));
    world.Clock.GoTo(warning.RetreatAt.AddMinutes(1));
    world.Reopen();
    WorldEventView result = world.Snapshot().World!.LastEvent!;
    Equal(WorldEventStage.Resolved, result.Stage);
    Equal(3 - result.CivilianLosses, world.Snapshot().World!.Population);
    True(result.BuildingsHit > 0);
    True(result.BuildingsHit <= WorldRules.Events.Single(rule => rule.Id == warning.Id).MaximumBuildings);
    True(world.District(1).Buildings.Any(building => building.Condition is Condition.Severe or Condition.Ruined));
    world.Reopen();
    Equal(1, world.Engine.GetHistory().Count(entry => entry.EventType == "world_event_ended"));
    Equal("drill_unavailable", world.Engine.Execute(new StartWorldDrill("era_0_minor")).Code);
}

static void ResponseTime()
{
    using var world = new World("pito-power-0", unified: true);
    for (int i = 0; i < 12; i++)
        world.Earn(30);
    world.Ok(new BuyLand(0));
    world.Ok(new PurchaseBuilding("camp_shelter", 1, 0));
    world.Ok(new RecruitResidents());
    world.Ok(new BuyUtilityPack(1));
    world.Ok(new BuyUtilityPack(1));
    world.Clock.GoTo(world.Snapshot().NextNoticeAt!.Value);
    WorldEventView warning = world.Snapshot().World!.Event!;
    Equal(Severity.Critical, warning.Severity);
    Equal(TimeSpan.FromHours(24), warning.StartsAt - warning.WarnedAt);
    world.Clock.GoTo(warning.StartsAt);
    Equal(WorldEventStage.Active, world.Snapshot().World!.Event!.Stage);
    world.Earn(180);
    Equal(1L, world.Snapshot().Wallet.Gold);
    True(world.District(1).Buildings.All(building => building.Condition != Condition.Ruined));
    world.Ok(new BuyLand(1));
    world.Ok(new PurchaseBuilding("camp_watch", 1, 1));
    world.Ok(new ConvertCoins(Currency.Gold, Currency.Silver, 1));
    world.Ok(new ConvertCoins(Currency.Silver, Currency.Copper, 1));
    world.Ok(new BuySupplies(1));
    world.Clock.Pass(warning.Timing.Step);
    WorldEventView nextStep = world.Snapshot().World!.Event!;
    True(nextStep.Units.Any(unit => unit.Kind == WorldUnitKind.Scout));
    Equal(0, world.District(1).Supplies);
    True(world.District(1).Buildings.All(building => building.Condition != Condition.Ruined));
    world.Ok(new RecruitResidents());
    True(world.Snapshot().World!.Event!.Units.Any(unit => unit.Kind == WorldUnitKind.Civilian &&
        nextStep.Units.All(previous => previous.Id != unit.Id)));
}

static void DrillControls()
{
    Condition[] stages = [Condition.Intact, Condition.Damaged, Condition.Severe, Condition.Critical, Condition.Ruined];
    for (int i = 1; i < stages.Length; i++)
    {
        Equal(stages[i], WorldRules.Damage(stages[i - 1]));
        Equal(Condition.Intact, WorldRules.Repair(stages[i]));
    }
    using var world = new World(unified: true, drills: true, controls: true);
    world.Earn(30);
    world.Earn(30);
    world.Earn(30);
    world.Ok(new BuyLand(0));
    string buildingId = world.Ok(new PurchaseBuilding("camp_shelter", 1, 0)).EntityId!;
    world.Ok(new RecruitResidents());
    int lastHistory = world.Engine.GetHistory().Count;
    foreach (string scenario in new[] { "minor", "major", "critical", "riot" })
    {
        DateTimeOffset wallTime = world.Clock.UtcNow;
        world.Ok(new StartWorldDrill($"era_0_{scenario}"));
        WorldEventView before = world.Snapshot().World!.Event!;
        Equal(TimeSpan.FromSeconds(6), before.StartsAt - before.WarnedAt);
        world.Ok(new AdvanceWorldDrill(DrillCheckpoint.Combat));
        Equal(WorldEventStage.Active, world.Snapshot().World!.Event!.Stage);
        world.Ok(new AdvanceWorldDrill(DrillCheckpoint.Outcome));
        WorldEventView outcome = world.Snapshot().World!.LastEvent!;
        True(outcome.Drill);
        Equal(WorldEventStage.Resolved, outcome.Stage);
        Equal(wallTime, world.Snapshot().Now);
        world.Ok(new EndWorldDrill());
        Equal(Condition.Intact, world.Building(1, buildingId).Condition);
    }
    world.Ok(new StartWorldDrill("era_6_critical"));
    world.Ok(new AdvanceWorldDrill(DrillCheckpoint.Combat));
    True(world.Snapshot().World!.Event!.Units.Any(unit => unit is { Hostile: true, Kind: WorldUnitKind.Alien }));
    world.Ok(new EndWorldDrill());
    Equal(lastHistory, world.Engine.GetHistory().Count);
}

static void UpgradeOldRaidTiming()
{
    using var world = new World(unified: true);
    world.Earn(30);
    world.Earn(30);
    world.Earn(30);
    world.Ok(new BuyLand(0));
    string id = world.Ok(new PurchaseBuilding("camp_shelter", 1, 0)).EntityId!;
    world.Ok(new RecruitResidents());
    world.Clock.GoTo(world.Snapshot().NextNoticeAt!.Value);
    WorldEventView warning = world.Snapshot().World!.Event!;
    world.Clock.GoTo(warning.StartsAt);
    world.Snapshot();
    world.Engine.Dispose();

    // Pretend the recorded combat was last written by the old second-based engine.
    var settings = new SqliteConnectionStringBuilder { DataSource = world.Options.DatabasePath, Pooling = false };
    using (var db = new SqliteConnection(settings.ToString()))
    {
        db.Open();
        using SqliteCommand query = db.CreateCommand();
        query.CommandText = "SELECT payload FROM city_state WHERE id = 1";
        JsonNode state = JsonNode.Parse((string)query.ExecuteScalar()!)!;
        JsonObject episode = state["world"]!["event"]!.AsObject();
        episode.Remove("timingRevision");
        episode["tick"] = 9;
        episode["buildingsHit"] = new JsonArray(JsonValue.Create(id));
        state["districts"]![0]!["buildings"]![0]!["condition"] = "damaged";
        query.CommandText = "UPDATE city_state SET payload = $data WHERE id = 1";
        query.Parameters.AddWithValue("$data", state.ToJsonString());
        Equal(1, query.ExecuteNonQuery());
    }

    world.Clock.Pass(TimeSpan.FromHours(12));
    world.Reopen();
    WorldEventView moved = world.Snapshot().World!.Event!;
    Equal(WorldEventStage.Warning, moved.Stage);
    Equal(world.Clock.UtcNow, moved.WarnedAt);
    Equal(warning.StartsAt - warning.WarnedAt, moved.StartsAt - moved.WarnedAt);
    Equal(Condition.Damaged, world.Building(1, id).Condition);
    Equal(1, moved.BuildingsHit);
    world.Reopen();
    Equal(moved.StartsAt, world.Snapshot().World!.Event!.StartsAt);
    Equal(1, world.Engine.GetHistory().Count(entry => entry.EventType == "world_event_rescheduled"));
}

static void RiotWarning()
{
    static void BuildTown(World world)
    {
        for (int i = 0; i < 24; i++)
            world.Earn(30);
        for (int i = 0; i < 8; i++)
        {
            world.Ok(new BuyLand(i));
            world.Ok(new PurchaseBuilding(i % 2 == 0 ? "camp_watch" : "camp_shelter", 1, i));
        }
        world.Ok(new RecruitResidents(2));
        world.Ok(new BuySupplies(1, 2));
        world.Earn(30);
        world.Earn(30);
    }

    using var world = new World("pito-power-4", unified: true);
    BuildTown(world);
    DateTimeOffset expiry = world.District(1).ReserveUntil!.Value;
    world.Clock.GoTo(expiry);
    Equal(false, world.District(1).HasPower);
    world.Clock.GoTo(expiry + WorldRules.OutageWarning);
    WorldEventView warning = world.Snapshot().World!.Event!;
    Equal(WorldEventKind.Riot, warning.Kind);
    Equal(expiry + WorldRules.OutageToRiot, warning.StartsAt);
    Equal(TimeSpan.FromMinutes(45), warning.StartsAt - warning.WarnedAt);
    Equal(2L, world.Snapshot().Wallet.Copper);
    Equal("insufficient_coins", world.Engine.Execute(new BuyUtilityPack(1)).Code);
    world.Earn(30);
    world.Ok(new BuyUtilityPack(1));
    Equal(0L, world.Snapshot().Wallet.Copper);
    True(world.District(1).HasPower);
    Equal<WorldEventView?>(null, world.Snapshot().World!.Event);
    True(world.Engine.GetHistory().Any(entry => entry.EventType == "world_event_averted"));

    using var unprotected = new World("pito-power-4", unified: true);
    BuildTown(unprotected);
    DateTimeOffset blackout = unprotected.District(1).ReserveUntil!.Value;
    unprotected.Clock.GoTo(blackout);
    foreach (BuildingView post in unprotected.District(1).Buildings.Where(building => building.CatalogId == "camp_watch"))
        unprotected.Ok(new DemolishBuilding(post.Id));
    var conditions = unprotected.District(1).Buildings.ToDictionary(building => building.Id, building => building.Condition);
    unprotected.Clock.GoTo(blackout.AddHours(2).AddSeconds(-1));
    True(unprotected.District(1).Buildings.All(building => building.Condition == conditions[building.Id]));
    unprotected.Clock.GoTo(blackout.AddHours(2));
    True(unprotected.District(1).Buildings.Any(building => building.Condition != conditions[building.Id]));
    unprotected.Clock.GoTo(blackout.AddHours(4).AddSeconds(-1));
    True(unprotected.District(1).Buildings.All(building => building.Condition != Condition.Ruined || conditions[building.Id] == Condition.Ruined));
    unprotected.Clock.GoTo(blackout.AddHours(4));
    True(unprotected.District(1).Buildings.Any(building => building.Condition == Condition.Ruined && conditions[building.Id] != Condition.Ruined));
}

static void ModernResponse()
{
    using var world = new World(controls: true);
    for (int i = 0; i < 40; i++)
        world.Earn(30);
    for (int i = 0; i < 18; i++)
        world.Earn(60);
    for (int i = 0; i < 7; i++)
        world.Earn(180);
    world.Ok(new PurchaseBuilding("tower_residential", 1, 0));
    world.ReopenUnified();
    for (int plot = world.Snapshot().World!.OwnedPlots; plot < 10; plot++)
        world.Ok(new BuyLand(plot));
    world.Ok(new PurchaseBuilding("modern_police", 1, 4));
    world.Ok(new PurchaseBuilding("modern_command", 1, 7));
    world.Ok(new StartWorldDrill("era_5_major"));
    world.Clock.GoTo(world.Snapshot().World!.Event!.StartsAt);
    WorldEventView first = world.Snapshot().World!.Event!;
    True(first.Units.Where(unit => unit.Hostile).All(unit => unit.Kind == WorldUnitKind.ArmedCrew));
    WorldUnitView car = first.Units.Single(unit => unit.Kind == WorldUnitKind.PoliceCar);
    True(first.Units.Any(unit => unit.Kind == WorldUnitKind.Helicopter));
    True(first.Units.All(unit => unit.Kind != WorldUnitKind.Patrol));

    bool carMoved = false, carArrived = false, officersFired = false, helicopterFired = false;
    for (int i = 0; i < 12; i++)
    {
        world.Clock.Pass(TimeSpan.FromSeconds(1));
        WorldView city = world.Snapshot().World!;
        WorldEventView episode = city.Event ?? city.LastEvent!;
        WorldUnitView current = episode.Units.Single(unit => unit.Id == car.Id);
        carMoved |= current.Position != car.Position;
        carArrived |= current.Action == WorldUnitAction.Deploying;
        WorldUnitView[] officers = episode.Units.Where(unit => unit.Kind == WorldUnitKind.Patrol).ToArray();
        if (officers.Length > 0)
        {
            True(carArrived);
            Equal(2, officers.Length);
            True(officers.Any(officer => officer.Position != current.Position));
        }
        True(current.TargetPosition is null);
        officersFired |= officers.Any(officer => officer.TargetPosition is not null);
        helicopterFired |= episode.Units.Any(unit => unit.Kind == WorldUnitKind.Helicopter && unit.TargetPosition is not null);
    }
    Equal((true, true, true, true), (carMoved, carArrived, officersFired, helicopterFired));
    world.Ok(new EndWorldDrill());
    foreach (var (id, kind) in new[]
    {
        ("era_3_critical", WorldUnitKind.SiegeRam), ("era_4_minor", WorldUnitKind.SteamEngine),
        ("era_6_minor", WorldUnitKind.Drone), ("era_6_critical", WorldUnitKind.Alien)
    })
    {
        world.Ok(new StartWorldDrill(id));
        world.Ok(new AdvanceWorldDrill(DrillCheckpoint.Combat));
        True(world.Snapshot().World!.Event!.Units.Any(unit => unit.Hostile && unit.Kind == kind));
        world.Ok(new EndWorldDrill());
    }
}

static void MigrationAndRiot()
{
    using var world = new World();
    world.Earn(180);
    string id = world.Ok(new PurchaseBuilding("tower_residential", 1, 0)).EntityId!;
    Coins wallet = world.Snapshot().Wallet;
    world.ReopenUnified();
    CitySnapshot before = world.Snapshot();
    Equal(Era.Modern, before.World!.Era);
    Equal(1, before.Districts.Count);
    Equal(wallet, before.Wallet);
    True(File.Exists(world.Options.DatabasePath + ".classic"));
    True(before.Districts[0].Buildings.Any(building => building.Id == id));
    True(before.Blueprints.Any(blueprint => blueprint.PlacedBuildingId == id));
    world.Ok(new StartWorldDrill("era_5_riot"));
    Equal("drill_controls_unavailable", world.Engine.Execute(new AdvanceWorldDrill(DrillCheckpoint.Combat)).Code);
    Equal(false, world.District(1).HasPower);
    WorldView warned = world.Snapshot().World!;
    DateTimeOffset begins = warned.Event!.StartsAt;
    world.Clock.GoTo(begins);
    WorldEventView active = world.Snapshot().World!.Event!;
    True(active.Units.Any(unit => unit.Kind == WorldUnitKind.Rioter));
    True(active.Units.Any(unit => unit.Kind == WorldUnitKind.Vehicle));
    foreach (WorldUnitView rioter in active.Units.Where(unit => unit.Kind == WorldUnitKind.Rioter))
    {
        WorldResidentView existing = warned.Residents.Single(resident => resident.Id == rioter.Id);
        Equal(existing.At(begins).Position, rioter.Position);
        Equal(existing.At(begins).FacingRight, rioter.FacingRight);
        Equal(id, rioter.TargetBuildingId);
    }
    world.Clock.Pass(TimeSpan.FromSeconds(1));
    Equal(0, world.Snapshot().World!.Event!.BuildingsHit);
    world.Clock.Pass(TimeSpan.FromSeconds(50));
    WorldEventView result = world.Snapshot().World!.LastEvent!;
    True(result.Drill && result.VehiclesHit > 0 && result.BuildingsHit > 0);
    world.Ok(new EndWorldDrill());
    Equal(wallet, world.Snapshot().Wallet);
    Equal(Condition.Intact, world.Building(1, id).Condition);
    Equal(0, world.Snapshot().World!.DamagedVehicles);
    True(world.District(1).HasPower);
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"Expected '{expected}', got '{actual}'.");
}

static void True(bool condition)
{
    if (!condition)
        throw new Exception("Expected a true condition.");
}

internal sealed class FakeClock : IGameClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
    public TimeSpan AwakeTime { get; private set; }

    public void Pass(TimeSpan time, bool awake = true)
    {
        UtcNow += time;
        if (awake)
            AwakeTime += time;
    }

    public void GoTo(DateTimeOffset time)
    {
        if (time < UtcNow)
            throw new InvalidOperationException("Test attempted to move backwards.");
        UtcNow = time;
    }
}

internal sealed class World : IDisposable
{
    private readonly Func<bool>? focusActivity;
    private readonly Func<TimeSpan?>? awayFor;
    public FakeClock Clock { get; } = new();
    public EngineOptions Options { get; private set; }
    public PitoRealmEngine Engine { get; private set; }

    public World(string seed = "pito-demo", bool unified = false, bool drills = false, bool controls = false,
        Func<bool>? focusActivity = null, Func<TimeSpan?>? awayFor = null)
    {
        this.focusActivity = focusActivity;
        this.awayFor = awayFor;
        Options = new(Path.Combine(Path.GetTempPath(), $"PitoRealm-scenario-{Guid.NewGuid():N}.db"), seed,
            Unified: unified, EnableDrills: drills, EnableDrillControls: controls);
        Engine = new(Options, Clock, focusActivity, awayFor);
    }

    public void Reopen()
    {
        Engine.Dispose();
        Engine = new(Options, Clock, focusActivity, awayFor);
    }

    public void ReopenUnified()
    {
        Options = Options with { Unified = true, EnableDrills = true };
        Reopen();
    }

    public void ReopenForStudy(bool simulateVersionOne = false)
    {
        Engine.Dispose();
        if (simulateVersionOne)
        {
            using var database = new SqliteConnection($"Data Source={Options.DatabasePath};Pooling=False");
            database.Open();
            using SqliteCommand command = database.CreateCommand();
            command.CommandText = "DROP TABLE study_session; PRAGMA user_version = 1;";
            command.ExecuteNonQuery();
        }
        Options = Options with { EnableStudyTracking = true };
        Engine = new(Options, Clock, focusActivity, awayFor);
    }

    public CitySnapshot Snapshot() => Engine.GetSnapshot();
    public DistrictView District(int id) => Snapshot().Districts.Single(district => district.Id == id);
    public BuildingView Building(int district, string id) => District(district).Buildings.Single(building => building.Id == id);

    public CommandResult Ok(GameCommand command, string? id = null)
    {
        CommandResult result = Engine.Execute(command, id);
        if (!result.Success)
            throw new Exception($"{command} failed with {result.Code}.");
        return result;
    }

    public void Earn(int minutes)
    {
        Ok(new StartFocus(minutes));
        Clock.Pass(TimeSpan.FromMinutes(minutes));
        if (Snapshot().LastFocus is not { Status: FocusStatus.Completed } session || session.TargetMinutes != minutes)
            throw new Exception($"The {minutes} minute focus session did not complete.");
    }

    public void Dispose()
    {
        Engine.Dispose();
        foreach (string suffix in new[] { "", "-shm", "-wal", ".lock", ".classic" })
            File.Delete(Options.DatabasePath + suffix);
    }
}
