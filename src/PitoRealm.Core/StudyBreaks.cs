using System.Text.Json.Serialization;

namespace PitoRealm.Core;

public enum StudyBreakMode { Fixed, Accumulate }

public sealed record StudyBreakSettings(StudyBreakMode Mode = StudyBreakMode.Fixed, int StudyMinutes = 45,
    int BreakMinutes = 15, bool SoundEnabled = true,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool WaitForResume = false)
{
    public static StudyBreakSettings Default { get; } = new();
    public const int MaxStudyMinutes = 720;
    public const int MaxBreakMinutes = 120;
    public const int WarningLeadSeconds = 10;

    internal bool IsValid => Enum.IsDefined(Mode) && StudyMinutes is >= 1 and <= MaxStudyMinutes &&
        BreakMinutes is >= 1 and <= MaxBreakMinutes;
}

public sealed record StudyBreakView(StudyBreakMode Mode, long Phase, bool IsResting,
    long RemainingMilliseconds, long? UntilNextMilliseconds)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitingResume { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool WaitForResume { get; init; }
    [JsonIgnore]
    public bool PausesStudy => IsResting || AwaitingResume;
}

public sealed record ConfigureStudyBreaks(StudyBreakSettings Settings) : GameCommand;
public sealed record BeginStudyBreak(string SessionId) : GameCommand;
public sealed record EndStudyBreak(string SessionId) : GameCommand;

internal sealed record StudyBreakProgress(int IntervalMinutes, long Ticks);

internal sealed class FocusBreakData
{
    public StudyBreakSettings Settings { get; set; } = StudyBreakSettings.Default;
    public long NextStudyTicks { get; set; }
    public long Phase { get; set; }
    public long? StartedAtAwakeTicks { get; set; }
    public long EndsAtAwakeTicks { get; set; }
    public long PausedTicks { get; set; }
    public long BankAccountedAt { get; set; }
    public long? WaitingSinceAwakeTicks { get; set; }
    public long WaitedTicks { get; set; }

    [JsonIgnore]
    public long IntervalTicks => Settings.StudyMinutes * TimeSpan.TicksPerMinute;
    [JsonIgnore]
    public long DurationTicks => Settings.BreakMinutes * TimeSpan.TicksPerMinute;
    [JsonIgnore]
    public bool IsBankBreak => Settings.Mode == StudyBreakMode.Accumulate && StartedAtAwakeTicks.HasValue;
    [JsonIgnore]
    public long? PauseStartedAt => StartedAtAwakeTicks ?? WaitingSinceAwakeTicks;

    public void Begin(FocusData session, long awake, long duration)
    {
        session.ObserveGuard(false, awake);
        StartedAtAwakeTicks = BankAccountedAt = awake;
        EndsAtAwakeTicks = awake + duration;
        Phase++;
    }

    public void End(ChangeSet changes, long awake, bool waitForResume = false)
    {
        if (StartedAtAwakeTicks is not { } start)
            return;
        ChargeBank(changes, awake);
        PausedTicks += Math.Max(0, Math.Min(awake, EndsAtAwakeTicks) - start);
        StartedAtAwakeTicks = null;
        WaitingSinceAwakeTicks = waitForResume ? awake : null;
        Phase++;
    }

    public void Resume(ChangeSet changes, long awake)
    {
        if (WaitingSinceAwakeTicks is { } since)
        {
            WaitedTicks += Math.Max(0, awake - since);
            WaitingSinceAwakeTicks = null;
            Phase++;
        }
        else
            End(changes, awake);
    }

    public long BreakTicksAt(long awake) => PausedTicks + (StartedAtAwakeTicks is { } start
        ? Math.Max(0, Math.Min(awake, EndsAtAwakeTicks) - start) : 0);

    public long BankAt(GameState state, long awake) => IsBankBreak
        ? Math.Max(0, state.StudyBreakBankTicks - (awake - BankAccountedAt))
        : state.StudyBreakBankTicks;

    public void ChargeBank(ChangeSet changes, long awake)
    {
        if (!IsBankBreak || awake <= BankAccountedAt)
            return;
        changes.State.StudyBreakBankTicks = BankAt(changes.State, awake);
        BankAccountedAt = awake;
        changes.Dirty = true;
    }

    public void EarnBank(ChangeSet changes, FocusData session, long elapsed)
    {
        long periods = (elapsed - NextStudyTicks) / IntervalTicks + 1;
        NextStudyTicks += periods * IntervalTicks;
        long bank = changes.State.StudyBreakBankTicks;
        // Keep enough room to add the balance to the current awake timestamp.
        changes.State.StudyBreakBankTicks = bank + Math.Min(periods, (long.MaxValue / 2 - bank) / DurationTicks) * DurationTicks;
        session.ElapsedTicks = elapsed;
        changes.Dirty = true;
    }

    public StudyBreakProgress ProgressAt(long elapsed) =>
        new(Settings.StudyMinutes, Math.Clamp(IntervalTicks - (NextStudyTicks - elapsed), 0, IntervalTicks - 1));

    public StudyBreakView View(FocusData session, long awake, long elapsed)
    {
        bool resting = StartedAtAwakeTicks.HasValue;
        long? next = !session.IsStopwatch && (NextStudyTicks > session.TargetTicks ||
            NextStudyTicks == session.TargetTicks && Settings.Mode == StudyBreakMode.Fixed)
            ? null : ToMilliseconds(Math.Max(0, NextStudyTicks - elapsed));
        return new(Settings.Mode, Phase, resting,
            resting ? ToMilliseconds(EndsAtAwakeTicks - awake) : 0, PauseStartedAt.HasValue ? null : next)
        {
            AwaitingResume = WaitingSinceAwakeTicks.HasValue,
            WaitForResume = Settings.WaitForResume
        };
    }

    public static long ToMilliseconds(long ticks) => (ticks + TimeSpan.TicksPerMillisecond - 1) / TimeSpan.TicksPerMillisecond;
}
