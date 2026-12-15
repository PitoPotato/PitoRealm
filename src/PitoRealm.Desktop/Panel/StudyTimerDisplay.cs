using System.Windows;
using System.Windows.Controls;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

internal static class StudyTimerDisplay
{
    public static long Clock(FocusView focus) => focus.StudyBreak is { IsResting: true } rest
        ? rest.RemainingMilliseconds : focus.ClockMilliseconds;

    public static GameCommand? BreakCommand(FocusView? focus, CitySnapshot? snapshot) => focus?.StudyBreak switch
    {
        { PausesStudy: true } => new EndStudyBreak(focus.Id),
        { Mode: StudyBreakMode.Accumulate } when snapshot is { StudyBreakBankMilliseconds: > 0 } =>
            new BeginStudyBreak(focus.Id),
        _ => null
    };

    public static void ConfigureBreakButton(Button button, FocusView? focus, CitySnapshot? snapshot, bool busy)
    {
        StudyBreakView? rest = focus?.StudyBreak;
        button.Visibility = rest is { PausesStudy: true } or { Mode: StudyBreakMode.Accumulate }
            ? Visibility.Visible : Visibility.Collapsed;
        button.IsEnabled = !busy && BreakCommand(focus, snapshot) is not null;
        button.Content = rest switch
        {
            { AwaitingResume: true } => "Resume study",
            { IsResting: true, Mode: StudyBreakMode.Fixed } => "Skip break",
            { IsResting: true } => "Resume study",
            _ => "Take break"
        };
    }

    public static string BreakStatus(CitySnapshot snapshot, StudyBreakSettings settings)
    {
        long bank = snapshot.StudyBreakBankMilliseconds;
        StudyBreakView? rest = snapshot.ActiveFocus?.StudyBreak;
        return rest switch
        {
            { AwaitingResume: true } => "Break ended. Press Resume study when you’re back.",
            { IsResting: true, Mode: StudyBreakMode.Fixed, WaitForResume: true } =>
                "Study stays paused until you resume. Skipping discards the remaining break.",
            { IsResting: true, Mode: StudyBreakMode.Fixed } => "Study resumes when the break ends. Skipping discards the remaining break.",
            { IsResting: true } => "Resume study to keep the unused break time.",
            { Mode: StudyBreakMode.Fixed, UntilNextMilliseconds: { } next } => $"Next break in {Text.Clock(next)} of study",
            { Mode: StudyBreakMode.Fixed } => "No break before this session ends.",
            { Mode: StudyBreakMode.Accumulate, UntilNextMilliseconds: { } next } =>
                $"Saved break time {Text.Clock(bank)} · Next credit in {Text.Clock(next)} of study",
            { Mode: StudyBreakMode.Accumulate } => $"Saved break time {Text.Clock(bank)}",
            _ when snapshot.ActiveFocus is not null => "",
            _ when settings.Mode == StudyBreakMode.Fixed =>
                $"Automatic breaks · {settings.StudyMinutes} min study / {settings.BreakMinutes} min rest",
            _ => $"Earn {settings.BreakMinutes} min of break per {settings.StudyMinutes} min of study · Unused break ends with the session"
        };
    }

    public static string Progress(FocusView focus) =>
        Progress(focus.ElapsedMilliseconds, focus.IsStopwatch ? null : focus.TargetMinutes);

    public static string Progress(long elapsedMilliseconds, int? targetMinutes) => targetMinutes is { } target
        ? $"Studied {Text.Clock(elapsedMilliseconds)} / {Text.Clock(target * 60_000L)}"
        : $"Studied {Text.Clock(elapsedMilliseconds)}";

    public static string SummaryDetails(StudySessionSummary summary) =>
        $"Rest used {Text.Clock(summary.BreakMilliseconds)} · Unused break {Text.Clock(summary.BreakBalanceMilliseconds)}" +
        $" · Timer reward {RewardAmount(summary.RewardCoins)}";

    /// <summary>
    /// The next 30-minute block that changes the reward, such as " · 1 silver in 12 min". Empty when a countdown
    /// would finish first or the session is at its maximum length.
    /// </summary>
    public static string NextReward(FocusView focus) => NextReward(focus.ElapsedMilliseconds, focus.IsStopwatch ? null : focus.TargetMinutes);

    public static string NextReward(long elapsedMilliseconds, int? targetMinutes)
    {
        long next = (elapsedMilliseconds / 60_000 / 30 + 1) * 30;
        if (next > (targetMinutes ?? Rules.MaximumFocusMinutes))
            return "";
        long minutes = (next * 60_000 - elapsedMilliseconds + 59_999) / 60_000;
        return $" · {Text.Price(Rules.FocusEarnings(next))} in {minutes} min";
    }

    public static string RewardAmount(Coins reward) => reward == default ? "0 coins" : Text.Price(reward);
}
