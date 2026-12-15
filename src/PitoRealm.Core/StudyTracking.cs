namespace PitoRealm.Core;

public abstract record StudyCommand : GameCommand;
public sealed record SaveStudySubject(string Name, string? Id = null) : StudyCommand;
public sealed record SaveStudyTask(string Title, string SubjectId, DateOnly? DueOn,
    int? TargetMinutes, string? Id = null) : StudyCommand;
public sealed record SetStudyTaskDone(string Id, bool Done) : StudyCommand;
public sealed record SetWeeklyStudyTarget(int Minutes) : StudyCommand;
public sealed record LogStudy(DateOnly Day, int Minutes, string? SubjectId, string? TaskId, string? Note) : StudyCommand;
public sealed record UpdateStudyEntry(string Id, string? SubjectId, string? TaskId, string? Note) : StudyCommand;

public sealed record StudySubject(string Id, string Name);
public sealed record StudyTask(string Id, string Title, string SubjectId, DateOnly? DueOn,
    int? TargetMinutes, DateOnly? CompletedOn);

public enum StudySource { Timer, Manual, Imported }

public sealed record StudySessionSummary(int? TargetMinutes, long BreakMilliseconds,
    long BreakBalanceMilliseconds, Coins RewardCoins);

public sealed record StudyEntry(string Id, DateOnly Day, long ElapsedMilliseconds, string? SubjectId,
    string? TaskId, string Note, StudySource Source)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public StudySessionSummary? TimerSummary { get; init; }
}
public sealed record StudyTaskProgress(StudyTask Task, long Minutes, int? TodayMinutes,
    int? RemainingTodayMinutes, int? TomorrowMinutes);
public sealed record StudyDay(DateOnly Day, long Minutes);
public sealed record StudySubjectTime(string? SubjectId, long Minutes);
public sealed record StudyDayTotal(DateOnly Day, long ElapsedMilliseconds);
public sealed record StudySubjectTotal(string? SubjectId, long ElapsedMilliseconds, double Share);
public sealed record StudyPeriod(DateOnly Start, DateOnly End, long ElapsedMilliseconds, long SessionCount,
    IReadOnlyList<StudyDayTotal> Days, IReadOnlyList<StudySubjectTotal> Subjects);
public sealed record StudyMilestone(int Days, string Name, Coins Reward);
/// <summary>Milestone: first time a streak reaches a milestone. Rebuild: a later streak reaches it again.
/// Bonus: a recurring reward past the last milestone.</summary>
public enum StudyAwardKind { Milestone, Rebuild, Bonus }

public sealed record StudyAward(int Days, DateOnly Day, Coins Reward)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public StudyAwardKind Kind { get; init; }
}

public sealed record StudyStreak(int Current, int Best, long TodayMinutes, bool QualifiedToday,
    IReadOnlyList<int> UnlockedDays)
{
    /// <summary>Streak freezes held now, after any that cover missed days of the current streak.</summary>
    public int FreezeCards { get; init; }
    /// <summary>Missed days of the current streak covered by a freeze.</summary>
    public int FrozenDays { get; init; }
    /// <summary>Timer minutes this calendar week; reaching the weekly goal earns a freeze.</summary>
    public long WeekTimerMinutes { get; init; }
    public bool FreezeEarnedThisWeek { get; init; }
}
public sealed record StudyTimerProgress(long TodayMilliseconds, int CurrentStreak, int HighestMilestone);
public sealed record StudyCategories(long Revision, IReadOnlyList<StudySubject> Subjects, IReadOnlyList<StudyTask> Tasks);
public readonly record struct StudyHistoryCursor(DateOnly Day, long RowId);
public sealed record StudyHistoryFilter(DateOnly Start, DateOnly End, bool MatchSubject = false, string? SubjectId = null);
public sealed record StudyHistoryPage(long Revision, IReadOnlyList<StudyEntry> Entries, StudyHistoryCursor? Next);
public sealed record StudyDashboard(long Revision, DateOnly Today, int WeeklyTargetMinutes, long WeekMinutes,
    int TasksCompletedThisWeek, IReadOnlyList<StudyDay> WeekDays, IReadOnlyList<StudySubjectTime> WeekSubjects,
    IReadOnlyList<StudySubject> Subjects, IReadOnlyList<StudyTaskProgress> Tasks, StudyStreak Streak,
    IReadOnlyList<StudyEntry> History, bool HasMoreHistory)
{
    public StudyHistoryCursor? HistoryCursor { get; init; }
    public StudyEntry? LastSessionToday { get; init; }
    public StudyPeriod? TodayPeriod { get; init; }
    public StudyPeriod? LastSevenDays { get; init; }
    public StudyPeriod? LastThirtyDays { get; init; }
    public StudyPeriod? CalendarWeek { get; init; }
    public IReadOnlyList<StudyDayTotal> YearDays { get; init; } = [];
}

public static class StudyRules
{
    public const int DailyStreakMinutes = 60;
    public const int DefaultWeeklyMinutes = 150;
    public const int MaximumWeeklyMinutes = 7 * 24 * 60;
    public const int MaximumTaskMinutes = 525_600;
    public const int MaximumManualMinutes = 24 * 60;
    public const int MiniFrameMilestone = 14;
    /// <summary>Past the last milestone, every this many streak days pays one silver.</summary>
    public const int BonusSilverDays = 7;
    /// <summary>Past the last milestone, every this many streak days pays one gold.</summary>
    public const int BonusGoldDays = 30;
    /// <summary>A rebuilt streak pays this share of a milestone again, at most once per milestone in <see cref="RebuildCooldownDays"/>.</summary>
    public const int RebuildPercent = 50;
    public const int RebuildCooldownDays = 30;
    public const int MaximumFreezeCards = 2;

    public static IReadOnlyList<StudyMilestone> Milestones { get; } = Array.AsReadOnly<StudyMilestone>(
    [
        new(1, "First hour", new(1, 0, 0)),
        new(2, "Back at it", new(2, 0, 0)),
        new(3, "Getting started", new(0, 1, 0)),
        new(5, "Steady pace", new(1, 1, 0)),
        new(7, "Full week", new(0, 0, 1)),
        new(10, "Ten days strong", new(0, 1, 1)),
        new(14, "Two weeks", new(0, 0, 2)),
        new(21, "Three weeks", new(0, 1, 2)),
        new(30, "Thirty days", new(0, 0, 3)),
        new(45, "Forty-five days", new(0, 0, 4)),
        new(60, "Sixty days", new(0, 0, 5)),
        new(90, "Ninety days", new(0, 0, 7))
    ]);

    public static int LastMilestoneDays => Milestones[^1].Days;

    /// <summary>The recurring reward for reaching a streak day past the last milestone, or none.</summary>
    public static Coins BonusFor(int streakDays)
    {
        int past = streakDays - LastMilestoneDays;
        if (past <= 0)
            return default;
        return new(0, past % BonusSilverDays == 0 ? 1 : 0, past % BonusGoldDays == 0 ? 1 : 0);
    }

    /// <summary>Half a milestone's value, rounded down but at least one copper, paid in the largest coins.</summary>
    public static Coins RebuildReward(Coins milestone)
    {
        long silverValue = Rules.CoinExchangeRate(Currency.Silver, Currency.Copper);
        long goldValue = Rules.CoinExchangeRate(Currency.Gold, Currency.Silver) * silverValue;
        long copper = Math.Max(1, (milestone.Copper + milestone.Silver * silverValue + milestone.Gold * goldValue)
            * RebuildPercent / 100);
        long gold = copper / goldValue;
        copper -= gold * goldValue;
        long silver = copper / silverValue;
        return new(copper - silver * silverValue, silver, gold);
    }

    public static DateOnly WeekStart(DateOnly day) => day.AddDays(-((int)day.DayOfWeek + 6) % 7);

    public static DateOnly LocalDay(DateTimeOffset at) => DateOnly.FromDateTime(at.LocalDateTime);

    internal static TimeSpan TimeSinceMidnight(DateTimeOffset at, DateOnly day) => at - LocalMidnight(day);

    internal static DateTimeOffset NextLocalDay(DateTimeOffset at) => LocalMidnight(LocalDay(at).AddDays(1));

    private static DateTimeOffset LocalMidnight(DateOnly day)
    {
        DateTime midnight = day.ToDateTime(TimeOnly.MinValue);
        TimeZoneInfo zone = TimeZoneInfo.Local;
        // Some time zones advance their clocks at midnight.
        while (zone.IsInvalidTime(midnight))
            midnight = midnight.AddMinutes(1);
        TimeSpan offset = zone.IsAmbiguousTime(midnight)
            ? zone.GetAmbiguousTimeOffsets(midnight).Max() : zone.GetUtcOffset(midnight);
        return new DateTimeOffset(midnight, offset);
    }
}

internal sealed record StudyTimerDay(long Revision, DateOnly Day, StudyTimerProgress Saved);

internal sealed record FocusStudyDay(string Id, DateOnly Day, long ElapsedTicks, long TicksBeforeDay)
{
    public static FocusStudyDay Observe(FocusData focus, FocusStudyDay? last, DateTimeOffset at, long elapsed)
    {
        if (last?.Id != focus.Id)
            last = null;
        DateOnly day = StudyRules.LocalDay(at);
        long beforeDay = last?.TicksBeforeDay ?? 0;
        if (day != (last?.Day ?? StudyRules.LocalDay(focus.StartedAt)))
        {
            // On a day change, only credit new focus time that fits after midnight.
            long sinceMidnight = Math.Max(0, StudyRules.TimeSinceMidnight(at, day).Ticks);
            beforeDay = elapsed - Math.Clamp(elapsed - (last?.ElapsedTicks ?? 0), 0, sinceMidnight);
        }
        return new(focus.Id, day, elapsed, beforeDay);
    }
}

internal sealed class StudyProfile
{
    public int WeeklyTargetMinutes { get; set; } = StudyRules.DefaultWeeklyMinutes;
    public long Revision { get; set; } = 1;
    public List<StudySubject> Subjects { get; set; } = [];
    public List<StudyTask> Tasks { get; set; } = [];
    public List<int> UnlockedDays { get; set; } = [];
    public StudyAward? LastAward { get; set; }
    /// <summary>The day each freeze held now was earned. A freeze covers only days missed after it was earned.</summary>
    public List<DateOnly> FreezeCards { get; set; } = [];
    /// <summary>Missed days a freeze has covered. They keep a streak alive but do not add to it.</summary>
    public List<DateOnly> FrozenDays { get; set; } = [];
    public DateOnly? FreezeWeek { get; set; }
    /// <summary>When each milestone last paid a rebuild reward.</summary>
    public Dictionary<int, DateOnly> RebuildAwards { get; set; } = [];
    /// <summary>The last day whose streak rewards were settled, so later sessions that day pay nothing more.</summary>
    public DateOnly? RewardedDay { get; set; }
}

internal static class StudyTracking
{
    private const long Minute = 60_000;

    public static void Initialize(ChangeSet changes, bool importHistory)
    {
        changes.State.Study = new StudyProfile();
        if (importHistory)
            StudyJournal.Import(changes);
        changes.Dirty = true;
    }

    public static void RecordFocus(ChangeSet changes, FocusData focus, DateTimeOffset at)
    {
        if (changes.State.Study is not { } profile || focus.ElapsedTicks < TimeSpan.TicksPerMillisecond)
            return;
        long total = focus.ElapsedTicks / TimeSpan.TicksPerMillisecond;
        // A session that switched subjects is stored as one entry per part. The first keeps the session's id and
        // summary; the rest add a suffix so history can still count them as one session.
        var parts = focus.Parts
            .Select(part => (part.StudySubjectId, part.StudyTaskId, Milliseconds: part.ElapsedTicks / TimeSpan.TicksPerMillisecond))
            .ToList();
        long earlier = parts.Sum(part => part.Milliseconds);
        parts.Add((focus.StudySubjectId, focus.StudyTaskId, Math.Max(0, total - earlier)));
        if (parts.Count > 1 && parts[^1].Milliseconds < Rules.MinimumSavedStudyTicks / TimeSpan.TicksPerMillisecond)
        {
            // A last part under a minute joins the one before it.
            var last = parts[^1];
            parts.RemoveAt(parts.Count - 1);
            parts[^1] = parts[^1] with { Milliseconds = parts[^1].Milliseconds + last.Milliseconds };
        }

        // The flame counts only the time after midnight, which is the end of the session.
        long? dayMilliseconds = focus.StudyDayTicks / TimeSpan.TicksPerMillisecond;
        long afterMidnight = dayMilliseconds ?? total;
        var dayShares = new long[parts.Count];
        for (int index = parts.Count - 1; index >= 0; index--)
        {
            dayShares[index] = Math.Min(parts[index].Milliseconds, afterMidnight);
            afterMidnight -= dayShares[index];
        }

        DateOnly day = StudyRules.LocalDay(at);
        for (int index = 0; index < parts.Count; index++)
        {
            var (subjectId, taskId, milliseconds) = parts[index];
            StudyTask? task = profile.Tasks.Find(item => item.Id == taskId);
            var entry = new StudyEntry(index == 0 ? focus.Id : $"{focus.Id}{StudyJournal.PartSeparator}{index + 1}", day,
                milliseconds, subjectId ?? task?.SubjectId, task?.Id, "", StudySource.Timer)
            {
                TimerSummary = index == 0 ? focus.TimerSummary : null
            };
            // History and streak rewards use the whole session; rewards are settled once a day, so parts never pay twice.
            AddEntry(changes, profile, entry, at, eligible: true,
                dayMilliseconds: dayShares[index] == milliseconds ? null : dayShares[index]);
        }
    }

    public static StudyTimerDay TimerDay(ChangeSet changes, StudyProfile profile, DateOnly today)
    {
        StudyStreak streak = Streak(changes, profile, today);
        return new(profile.Revision, today, new(StudyJournal.DayMilliseconds(changes, today), streak.Current,
            profile.UnlockedDays.Count == 0 ? 0 : profile.UnlockedDays.Max()));
    }

    public static CommandResult Execute(ChangeSet changes, StudyCommand command, DateTimeOffset at)
    {
        if (changes.State.Study is not { } profile)
            return CommandResult.Error("study_unavailable");
        DateOnly today = StudyRules.LocalDay(at);
        CommandResult result = command switch
        {
            SaveStudySubject subject => SaveSubject(profile, subject),
            SaveStudyTask task => SaveTask(profile, task),
            SetStudyTaskDone done => SetDone(profile, done, today),
            SetWeeklyStudyTarget weekly => SetWeeklyTarget(profile, weekly.Minutes),
            LogStudy log => Log(changes, profile, log, at, today),
            UpdateStudyEntry edit => EditEntry(changes, profile, edit),
            _ => CommandResult.Error("unknown_command")
        };
        if (result.Success && command is not LogStudy)
            Touch(changes, profile);
        return result;
    }

    public static StudyCategories Categories(GameState state)
    {
        StudyProfile profile = state.Study ?? throw new InvalidOperationException("Study tracking is disabled for this save.");
        return new(profile.Revision, profile.Subjects.ToArray(), profile.Tasks.ToArray());
    }

    public static StudyDashboard Dashboard(ChangeSet changes, DateTimeOffset at, int historyLimit, StudyHistoryFilter? historyFilter)
    {
        StudyProfile profile = changes.State.Study ?? throw new InvalidOperationException("Study tracking is disabled for this save.");
        DateOnly today = StudyRules.LocalDay(at);
        DateOnly monday = today.AddDays(-((int)today.DayOfWeek + 6) % 7);
        DateOnly sunday = monday.AddDays(Math.Min(6, DateOnly.MaxValue.DayNumber - monday.DayNumber));
        DateOnly recentStart = today.AddDays(-Math.Min(6, today.DayNumber));
        DateOnly monthStart = today.AddDays(-Math.Min(29, today.DayNumber));
        var totals = StudyJournal.ReadDailyTotals(changes, monthStart, today);
        StudyPeriod calendarWeek = StudyJournal.Summarize(totals, monday, sunday);
        var taskTotals = StudyJournal.TaskTotals(changes, today);
        var tasks = profile.Tasks.Select(task =>
        {
            var (total, todayTime) = taskTotals.GetValueOrDefault(task.Id);
            return Plan(task, today, total, todayTime);
        }).ToArray();
        StudyHistoryPage history = StudyJournal.History(changes, historyLimit, filter: historyFilter);
        StudyEntry? lastSessionToday = historyFilter is null
            ? history.Entries.FirstOrDefault(entry => entry.Day == today)
            : StudyJournal.History(changes, 1, filter: new(today, today)).Entries.FirstOrDefault();
        return new(profile.Revision, today, profile.WeeklyTargetMinutes, calendarWeek.ElapsedMilliseconds / Minute,
            profile.Tasks.Count(task => task.CompletedOn >= monday && task.CompletedOn <= today),
            calendarWeek.Days.Select(day => new StudyDay(day.Day, day.ElapsedMilliseconds / Minute)).ToArray(),
            calendarWeek.Subjects.Select(subject => new StudySubjectTime(subject.SubjectId, subject.ElapsedMilliseconds / Minute)).ToArray(),
            profile.Subjects.ToArray(), tasks, Streak(changes, profile, today), history.Entries, history.Next is not null)
        {
            HistoryCursor = history.Next,
            LastSessionToday = lastSessionToday,
            TodayPeriod = StudyJournal.Summarize(totals, today, today),
            LastSevenDays = StudyJournal.Summarize(totals, recentStart, today),
            LastThirtyDays = StudyJournal.Summarize(totals, monthStart, today),
            CalendarWeek = calendarWeek,
            YearDays = StudyJournal.CalendarDays(changes, today)
        };
    }

    private static CommandResult SaveSubject(StudyProfile profile, SaveStudySubject command)
    {
        string name = command.Name?.Trim() ?? "";
        if (name.Length is < 1 or > 60)
            return CommandResult.Error("study_subject_name");
        if (profile.Subjects.Any(item => item.Id != command.Id && name.Equals(item.Name, StringComparison.OrdinalIgnoreCase)))
            return CommandResult.Error("study_subject_duplicate");
        int index = profile.Subjects.FindIndex(item => item.Id == command.Id);
        if (command.Id is not null && index < 0)
            return CommandResult.Error("study_subject_unavailable");
        var subject = new StudySubject(command.Id ?? NewId(), name);
        if (index < 0)
            profile.Subjects.Add(subject);
        else
            profile.Subjects[index] = subject;
        return CommandResult.Ok(subject.Id);
    }

    private static CommandResult SaveTask(StudyProfile profile, SaveStudyTask command)
    {
        string title = command.Title?.Trim() ?? "";
        if (title.Length is < 1 or > 120)
            return CommandResult.Error("study_task_title");
        if (!profile.Subjects.Exists(item => item.Id == command.SubjectId))
            return CommandResult.Error("study_subject_unavailable");
        if (command.TargetMinutes is < 1 or > StudyRules.MaximumTaskMinutes ||
            command.TargetMinutes.HasValue && command.DueOn is null)
            return CommandResult.Error("study_task_target");

        int index = profile.Tasks.FindIndex(item => item.Id == command.Id);
        if (command.Id is not null && index < 0)
            return CommandResult.Error("study_task_unavailable");
        DateOnly? completedOn = index >= 0 ? profile.Tasks[index].CompletedOn : null;
        var task = new StudyTask(command.Id ?? NewId(), title, command.SubjectId, command.DueOn, command.TargetMinutes, completedOn);
        if (index < 0)
            profile.Tasks.Add(task);
        else
            profile.Tasks[index] = task;
        return CommandResult.Ok(task.Id);
    }

    private static CommandResult SetDone(StudyProfile profile, SetStudyTaskDone command, DateOnly today)
    {
        int index = profile.Tasks.FindIndex(item => item.Id == command.Id);
        if (index < 0)
            return CommandResult.Error("study_task_unavailable");
        StudyTask task = profile.Tasks[index];
        profile.Tasks[index] = task with { CompletedOn = command.Done ? task.CompletedOn ?? today : null };
        return CommandResult.Ok(task.Id);
    }

    private static CommandResult SetWeeklyTarget(StudyProfile profile, int minutes)
    {
        if (minutes is < 1 or > StudyRules.MaximumWeeklyMinutes)
            return CommandResult.Error("study_weekly_target");
        profile.WeeklyTargetMinutes = minutes;
        return CommandResult.Ok();
    }

    private static CommandResult Log(ChangeSet changes, StudyProfile profile, LogStudy command, DateTimeOffset at, DateOnly today)
    {
        if (command.Day > today || command.Minutes is < 1 or > StudyRules.MaximumManualMinutes)
            return CommandResult.Error("study_session_time");
        if (!TryCategory(profile, command.SubjectId, command.TaskId, out string? subjectId))
            return CommandResult.Error("study_category_unavailable");
        string note = command.Note?.Trim() ?? "";
        if (note.Length > 500)
            return CommandResult.Error("study_note_length");
        var entry = new StudyEntry(NewId(), command.Day, command.Minutes * Minute,
            subjectId, command.TaskId, note, StudySource.Manual);
        // Manual time shows in history and statistics only. It never counts toward the streak or the game.
        AddEntry(changes, profile, entry, at, eligible: false);
        return CommandResult.Ok(entry.Id);
    }

    private static CommandResult EditEntry(ChangeSet changes, StudyProfile profile, UpdateStudyEntry command)
    {
        if (!TryCategory(profile, command.SubjectId, command.TaskId, out string? subjectId))
            return CommandResult.Error("study_category_unavailable");
        string note = command.Note?.Trim() ?? "";
        if (note.Length > 500)
            return CommandResult.Error("study_note_length");
        return StudyJournal.Update(changes, command.Id, subjectId, command.TaskId, note)
            ? CommandResult.Ok(command.Id) : CommandResult.Error("study_session_unavailable");
    }

    private static bool TryCategory(StudyProfile profile, string? subjectId, string? taskId, out string? resolvedSubject)
    {
        if (taskId is null)
        {
            resolvedSubject = subjectId;
            return subjectId is null || profile.Subjects.Exists(item => item.Id == subjectId);
        }
        StudyTask? task = profile.Tasks.Find(item => item.Id == taskId);
        resolvedSubject = task?.SubjectId;
        return task is not null && (subjectId is null || subjectId == task.SubjectId);
    }

    private static void AddEntry(ChangeSet changes, StudyProfile profile, StudyEntry entry, DateTimeOffset at,
        bool eligible, long? dayMilliseconds = null)
    {
        StudyJournal.Insert(changes, entry, eligible, dayMilliseconds);
        Touch(changes, profile);
        if (!eligible)
            return;

        // Freezes that cover missed days of this streak are spent now, before the day's rewards.
        StreakState state = Evaluate(changes, profile, entry.Day);
        if (state.Covered.Count > 0)
        {
            profile.FrozenDays.AddRange(state.Covered);
            foreach (DateOnly card in state.CardsUsed)
                profile.FreezeCards.Remove(card);
            changes.Record("study_streak_freeze_used", at, new { days = state.Covered });
        }
        EarnFreeze(changes, profile, entry.Day, at);

        StudyStreak streak = state.Streak;
        if (!streak.QualifiedToday || profile.RewardedDay == entry.Day || profile.LastAward?.Day == entry.Day)
            return;
        profile.RewardedDay = entry.Day;
        StudyMilestone? milestone = StudyRules.Milestones.FirstOrDefault(item => item.Days == streak.Current);
        if (milestone is not null && !profile.UnlockedDays.Contains(milestone.Days))
        {
            profile.UnlockedDays.Add(milestone.Days);
            Award(changes, profile, new StudyAward(milestone.Days, entry.Day, milestone.Reward), "study_streak_reward", at);
        }
        else if (milestone is not null && (!profile.RebuildAwards.TryGetValue(milestone.Days, out DateOnly last) ||
                 entry.Day.DayNumber - last.DayNumber >= StudyRules.RebuildCooldownDays))
        {
            profile.RebuildAwards[milestone.Days] = entry.Day;
            Award(changes, profile, new StudyAward(milestone.Days, entry.Day, StudyRules.RebuildReward(milestone.Reward))
            {
                Kind = StudyAwardKind.Rebuild
            }, "study_streak_rebuild", at);
        }
        if (StudyRules.BonusFor(streak.Current) is { } bonus && bonus != default)
            Award(changes, profile, new StudyAward(streak.Current, entry.Day, bonus) { Kind = StudyAwardKind.Bonus },
                "study_streak_bonus", at);
    }

    private static void Award(ChangeSet changes, StudyProfile profile, StudyAward award, string eventType, DateTimeOffset at)
    {
        profile.LastAward = award;
        changes.Record(eventType, at, award, award.Reward);
    }

    /// <summary>Reaching the weekly goal with timer study earns one freeze a week, up to the maximum held.</summary>
    private static void EarnFreeze(ChangeSet changes, StudyProfile profile, DateOnly day, DateTimeOffset at)
    {
        DateOnly week = StudyRules.WeekStart(day);
        if (profile.FreezeWeek == week ||
            StudyJournal.StreakMilliseconds(changes, week, day) < profile.WeeklyTargetMinutes * Minute)
            return;
        profile.FreezeWeek = week;
        if (profile.FreezeCards.Count >= StudyRules.MaximumFreezeCards)
            return;
        profile.FreezeCards.Add(day);
        changes.Record("study_streak_freeze_earned", at, new { day, held = profile.FreezeCards.Count });
    }

    private sealed record StreakState(StudyStreak Streak, List<DateOnly> Covered, List<DateOnly> CardsUsed);

    private static StudyStreak Streak(ChangeSet changes, StudyProfile profile, DateOnly today) =>
        Evaluate(changes, profile, today).Streak;

    private static StreakState Evaluate(ChangeSet changes, StudyProfile profile, DateOnly today)
    {
        var (todayTime, qualifiedDays) = StudyJournal.StreakDays(changes, today);
        var qualified = qualifiedDays.ToHashSet();
        var frozen = profile.FrozenDays.Select(day => day.DayNumber).Where(day => day < today.DayNumber).ToHashSet();
        int earliest = qualified.Concat(frozen).DefaultIfEmpty(int.MaxValue).Min();
        bool qualifiedToday = qualified.Contains(today.DayNumber);

        // Walk back from yesterday. A run of missed days is covered only if the held freezes can cover all of
        // them together with the ones already covered, and a streak day lies before it.
        int current = qualifiedToday ? 1 : 0;
        var gaps = new List<int>();
        List<DateOnly> cardsUsed = [];
        int day = today.DayNumber - 1;
        while (day >= earliest)
        {
            if (qualified.Contains(day))
                current++;
            else if (!frozen.Contains(day))
            {
                int end = day;
                while (day >= earliest && !qualified.Contains(day) && !frozen.Contains(day))
                    day--;
                if (day < earliest)
                    break;
                var trial = new List<int>(gaps);
                for (int missed = day + 1; missed <= end; missed++)
                    trial.Add(missed);
                if (AssignFreezes(trial, profile.FreezeCards) is not { } used)
                    break;
                gaps = trial;
                cardsUsed = used;
                continue;
            }
            day--;
        }

        // Best counts streak days across committed freezes; the current streak may also use pending ones.
        int best = current;
        int run = 0;
        int previous = -2;
        foreach (int streakDay in qualified.Concat(frozen).Order())
        {
            run = streakDay == previous + 1 ? run : 0;
            if (qualified.Contains(streakDay))
                run++;
            previous = streakDay;
            best = Math.Max(best, run);
        }

        DateOnly week = StudyRules.WeekStart(today);
        var streak = new StudyStreak(current, best, todayTime / Minute, qualifiedToday, profile.UnlockedDays.ToArray())
        {
            FreezeCards = profile.FreezeCards.Count - cardsUsed.Count,
            FrozenDays = gaps.Count + CountFrozenInRun(),
            WeekTimerMinutes = StudyJournal.StreakMilliseconds(changes, week, today) / Minute,
            FreezeEarnedThisWeek = profile.FreezeWeek == week
        };
        return new(streak, gaps.Order().Select(DateOnly.FromDayNumber).ToList(), cardsUsed);

        int CountFrozenInRun()
        {
            if (current == 0)
                return 0;
            int count = 0;
            for (int back = today.DayNumber - 1; back >= earliest; back--)
            {
                if (frozen.Contains(back))
                    count++;
                else if (!qualified.Contains(back) && !gaps.Contains(back))
                    break;
            }
            return count;
        }
    }

    /// <summary>Gives each missed day a freeze earned before it, oldest first. Null when they cannot all be covered.</summary>
    private static List<DateOnly>? AssignFreezes(List<int> missed, List<DateOnly> cards)
    {
        if (missed.Count > cards.Count)
            return null;
        var available = cards.Order().ToList();
        var used = new List<DateOnly>();
        foreach (int day in missed.Order())
        {
            int index = available.FindIndex(card => card.DayNumber < day);
            if (index < 0)
                return null;
            used.Add(available[index]);
            available.RemoveAt(index);
        }
        return used;
    }

    private static StudyTaskProgress Plan(StudyTask task, DateOnly today, long total, long todayTime)
    {
        long minutes = total / Minute;
        if (task.TargetMinutes is not { } target || task.DueOn is not { } due || task.CompletedOn is not null)
            return new(task, minutes, null, null, null);

        int daysAfterToday = Math.Max(0, due.DayNumber - today.DayNumber);
        long targetTime = target * Minute;
        long remaining = Math.Max(0, targetTime - total);
        long atStartOfDay = Math.Max(0, targetTime - (total - todayTime));
        // Keep today's target stable as work gets logged. Redistribute any surplus from tomorrow.
        int todayQuota = DivideMinutes(atStartOfDay, daysAfterToday + 1);
        long todayLeftTime = Math.Clamp(todayQuota * Minute - todayTime, 0, remaining);
        int todayLeft = DivideMinutes(todayLeftTime, 1);
        int? tomorrow = daysAfterToday == 0 ? null : DivideMinutes(remaining - todayLeftTime, daysAfterToday);
        return new(task, minutes, todayQuota, todayLeft, tomorrow);
    }

    private static int DivideMinutes(long milliseconds, int days)
    {
        long divisor = Minute * days;
        return (int)((Math.Max(0, milliseconds) + divisor - 1) / divisor);
    }

    private static void Touch(ChangeSet changes, StudyProfile profile)
    {
        profile.Revision++;
        changes.Dirty = true;
    }

    private static string NewId() => Guid.NewGuid().ToString("N");
}
