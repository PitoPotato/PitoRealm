using System.Globalization;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Threading;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class StudyTimerPanel : UserControl
{
    private readonly GameService game;
    private readonly Action showSettings;
    private readonly DispatcherTimer animation;
    private FocusView? session;
    private StudyCategories? categoryCatalog;
    private StudyTask? presetTask;
    private string? resultId;
    // Results of sessions that ended before this panel existed, or long ago, are history, not news.
    private static readonly TimeSpan FreshResult = TimeSpan.FromMinutes(15);
    private readonly DateTimeOffset createdAt = DateTimeOffset.UtcNow;
    private string? dismissedSummary;
    private bool built;
    private bool busy;
    private bool confirmCancel;
    private bool loadingCategories;
    private bool updatingCategories;
    private bool canPresent = true;
    private bool windowMinimized;
    private int flameStage;
    private int flameFrame;
    private bool restingFlame;
    private (int Count, int Milestone)? medal;

    public StudyTimerPanel(GameService game, Action showSettings)
    {
        this.game = game;
        this.showSettings = showSettings;
        InitializeComponent();
        animation = new DispatcherTimer(DispatcherPriority.Background, Dispatcher);
        animation.Tick += (_, _) =>
        {
            flameFrame = StudyFlame.NextFrame(flameFrame, restingFlame);
            DrawFlame();
        };
        ApplyFlameStage(null, false);
        RenderMedal(null);
        FocusGuardSettings saved = game.FocusSettings;
        GuardEnabled.IsChecked = saved.Enabled;
        PauseWhenAway.IsChecked = saved.AwayMinutes > 0;
        GuardBrowsers.IsChecked = saved.IncludeBrowsers;
        AppNamesBox.Text = string.Join(", ", saved.Apps);
        AllowedTitlesBox.Text = string.Join(", ", saved.Titles);
        built = true;
        OnGuardChanged(this, new RoutedEventArgs());
        UpdateSetup();
        IsVisibleChanged += OnVisibilityChanged;
    }

    public void Open(StudyTask? task)
    {
        if (!busy && game.Latest?.ActiveFocus is null && task is not null)
            presetTask = task;
        RefreshCategories();
        UpdateSetup();
    }

    private void OnSettings(object sender, RoutedEventArgs args) => showSettings();

    private void OnVisibilityChanged(object sender, DependencyPropertyChangedEventArgs args)
    {
        if (IsVisible)
        {
            game.Updated += OnUpdate;
            game.ClockUpdated += OnUpdate;
            SystemParameters.StaticPropertyChanged += OnMotionPreference;
            if (game.Latest is { } snapshot)
                Render(snapshot);
            RefreshCategories();
            UpdateSetup();
            UpdateAnimation();
        }
        else
        {
            game.Updated -= OnUpdate;
            game.ClockUpdated -= OnUpdate;
            SystemParameters.StaticPropertyChanged -= OnMotionPreference;
            animation.Stop();
            if (confirmCancel)
                SetStatus("");
            confirmCancel = false;
        }
    }

    private void OnUpdate(CitySnapshot snapshot)
    {
        _ = Dispatcher.BeginInvoke(() =>
        {
            if (IsVisible && canPresent && !windowMinimized)
                Render(game.Latest ?? snapshot);
        });
    }

    private void Render(CitySnapshot snapshot)
    {
        if (confirmCancel && (session?.Id != snapshot.ActiveFocus?.Id ||
                              session?.StudyBreak?.Phase != snapshot.ActiveFocus?.StudyBreak?.Phase))
        {
            confirmCancel = false;
            SetStatus("");
        }
        session = snapshot.ActiveFocus;
        UpdateStudyContext();
        RefreshCategories();
        RenderMedal(snapshot.StudyTimer);
        ApplyFlameStage(snapshot.StudyTimer, session?.StudyBreak?.PausesStudy == true);
        BreakNote.Text = StudyTimerDisplay.BreakStatus(snapshot, snapshot.BreakSettings ?? StudyBreakSettings.Default);
        UpdateAnimation();
        Setup.Visibility = session is null ? Visibility.Visible : Visibility.Collapsed;
        Running.Visibility = session is null ? Visibility.Collapsed : Visibility.Visible;
        TimeProgress.Visibility = session is { IsStopwatch: false } ? Visibility.Visible : Visibility.Collapsed;
        ShowSessionSummary(session is null && IsFresh(snapshot.LastFocus) ? snapshot.LastFocus : null);
        if (session is { } active)
        {
            bool resting = active.StudyBreak?.IsResting == true;
            bool waiting = active.StudyBreak?.AwaitingResume == true;
            ClockFace.Text = Text.Clock(StudyTimerDisplay.Clock(active));
            ClockNote.Text = resting ? "Break time remaining" : active.IsStopwatch ? "Study time recorded" : "Study time remaining";
            if (!active.IsStopwatch)
                TimeProgress.Value = active.ElapsedMilliseconds / (active.TargetMinutes * 60_000.0);
            string guard = waiting ? "Waiting to resume" : resting ? "On a break" :
                active.AwayPaused ? "Paused · away from keyboard · move the mouse or type to resume" :
                active.GuardPaused ? "Paused · return to studying to resume" :
                active.GuardEnabled ? "Studying · focus guard on" : "Studying";
            if (GuardNote.Text != guard)
                GuardNote.Text = guard;
            Coins earned = Rules.FocusEarnings(active.ElapsedMilliseconds / 60_000);
            RunningReward.Text = $"{StudyTimerDisplay.Progress(active)} · Reward if saved now {StudyTimerDisplay.RewardAmount(earned)}{StudyTimerDisplay.NextReward(active)}";
            UpdateBreakAction();
            DiscardButton.Content = confirmCancel ? "Confirm discard" : "Discard session";
            return;
        }

        UpdateSetup();
        if (snapshot.LastFocus is not { } last || last.Id == resultId)
            return;
        resultId = last.Id;
        if (!IsFresh(last))
            return;
        if (last is { Status: FocusStatus.Completed, EndedAt: { } ended } && ended >= createdAt && IsVisible)
            Celebration.CoinBurst(FlameStage, last.RewardCoins);
        SetStatus(last.Status switch
        {
            FocusStatus.Completed when last.TimerSummary is not null => "",
            FocusStatus.Completed when last.RewardCoins != default =>
                $"Studied for {Text.Duration(last.ElapsedMilliseconds)} · earned {Text.Price(last.RewardCoins)}.",
            FocusStatus.Completed => $"Studied for {Text.Duration(last.ElapsedMilliseconds)} · saved to your history.",
            FocusStatus.Cancelled when last.ElapsedMilliseconds < Rules.MinimumSavedStudyTicks / TimeSpan.TicksPerMillisecond =>
                "Under 1 minute of study · not saved to your history.",
            FocusStatus.Cancelled => "Session canceled.",
            FocusStatus.Interrupted => "Closing the app interrupted the previous session.",
            _ => ""
        });
    }

    private void OnSummaryDone(object sender, RoutedEventArgs args)
    {
        dismissedSummary = game.Latest?.LastFocus?.Id;
        SessionSummary.Visibility = Visibility.Collapsed;
        SetStatus("");
        StartButton.Focus();
    }

    private bool IsFresh(FocusView? last) => IsFreshResult(last, createdAt, DateTimeOffset.UtcNow);

    internal static bool IsFreshResult(FocusView? last, DateTimeOffset panelCreated, DateTimeOffset now) =>
        last?.EndedAt is { } ended && (ended >= panelCreated || now - ended < FreshResult);

    private void ShowSessionSummary(FocusView? last)
    {
        if (last is not { Status: FocusStatus.Completed, TimerSummary: { } summary } || last.Id == dismissedSummary)
        {
            SessionSummary.Visibility = Visibility.Collapsed;
            return;
        }

        string reward = last.RewardCoins == default ? "" : $" · +{Text.Price(last.RewardCoins)}";
        SummaryTitle.Text = (last.SavedEarly ? "Session saved early" : "Session saved") + reward;
        SummaryStudy.Text = StudyTimerDisplay.Progress(last);
        SummaryBreaks.Text = StudyTimerDisplay.SummaryDetails(summary);
        SessionSummary.Visibility = Visibility.Visible;
    }

    private void OnModeChanged(object sender, RoutedEventArgs args) => UpdateSetup();

    private void OnPreset(object sender, RoutedEventArgs args)
    {
        if (built && sender is RadioButton { Tag: string value })
            DurationBox.Text = value;
    }

    private void OnDurationChanged(object sender, TextChangedEventArgs args)
    {
        if (!built)
            return;
        SetPreset(Preset30, "30");
        SetPreset(Preset60, "60");
        SetPreset(Preset180, "180");
        UpdateSetup();

        void SetPreset(RadioButton button, string value)
        {
            bool selected = DurationBox.Text.Trim() == value;
            if (button.IsChecked == selected)
                return;
            built = false;
            button.IsChecked = selected;
            built = true;
        }
    }

    private int? EnteredMinutes() =>
        int.TryParse(DurationBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int minutes) &&
        minutes is >= Rules.MinimumFocusMinutes and <= Rules.MaximumFocusMinutes ? minutes : null;

    private void UpdateSetup()
    {
        if (!built || session is not null)
            return;
        bool stopwatch = StopwatchMode.IsChecked == true;
        int? minutes = EnteredMinutes();
        CountdownSetup.Visibility = CustomDurationRow.Visibility = stopwatch ? Visibility.Collapsed : Visibility.Visible;
        // The folded options still say what they are set to, so most sessions start without opening them.
        OptionsSummary.Text = string.Join(" · ",
            stopwatch ? "Stopwatch" : minutes is { } custom ? $"Countdown {custom} min" : "Countdown",
            PauseWhenAway.IsChecked == true ? "away pause on" : "away pause off",
            GuardEnabled.IsChecked == true ? "focus guard on" : "focus guard off");
        ClockFace.Text = stopwatch ? "00:00" : minutes is { } duration ? Text.Clock(duration * 60_000L) : "--:--";
        ClockNote.Text = stopwatch ? "Stop the timer when you're done" : "Save anytime or finish the countdown";
        SessionReward.Text = stopwatch
            ? "Rewards on stop: 3 hours → gold, 60 min → silver, 30 min → copper."
            : minutes is { } target ? $"Reward · {RewardLabel(Rules.FocusEarnings(target))}"
            : $"Enter {Rules.MinimumFocusMinutes} to {Rules.MaximumFocusMinutes} minutes.";
        StartButton.Content = stopwatch ? "Start stopwatch" : minutes is null ? "Start" : $"Start {minutes} min";
        StartButton.IsEnabled = !busy && CanStartWithCategory && (stopwatch || minutes.HasValue);
    }

    private void OnOptionChanged(object sender, RoutedEventArgs args) => UpdateSetup();

    private void OnGuardChanged(object sender, RoutedEventArgs args)
    {
        if (!built)
            return;
        GuardOptions.Visibility = GuardEnabled.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        UpdateSetup();
    }

    private async void OnCaptureApp(object sender, RoutedEventArgs args)
    {
        CaptureApp.IsEnabled = false;
        CaptureNote.Text = "Switch to the app you want to add within 5 seconds.";
        await Task.Delay(TimeSpan.FromSeconds(5));
        if (IsVisible && session is null && GuardEnabled.IsChecked == true)
        {
            if (FocusGuard.ReadForegroundApp() is { } app)
            {
                AppNamesBox.Text = string.Join(", ", FocusGuardSettings.ParseApps(AppNamesBox.Text + ", " + app));
                CaptureNote.Text = $"Added {app}.";
            }
            else
                CaptureNote.Text = "No app detected. Switch to the app and wait for the 5-second capture.";
        }
        CaptureApp.IsEnabled = true;
    }

    private void UpdateBreakAction()
    {
        StudyTimerDisplay.ConfigureBreakButton(BreakAction, session, game.Latest, busy);
        EndButton.Style = StudyTimerDisplay.BreakCommand(session, game.Latest) is null
            ? (Style)FindResource("PrimaryButton") : (Style)FindResource(typeof(Button));
    }

    private async void OnBreakAction(object sender, RoutedEventArgs args)
    {
        if (!busy && StudyTimerDisplay.BreakCommand(session, game.Latest) is { } command)
        {
            confirmCancel = false;
            await Run(() => game.ExecuteAsync(command));
        }
    }

    private async void OnStart(object sender, RoutedEventArgs args) => await StartSession();

    private async Task StartSession()
    {
        if (busy || !CanStartWithCategory)
            return;
        int? minutes = null;
        if (StopwatchMode.IsChecked != true)
        {
            minutes = EnteredMinutes();
            if (minutes is null)
                return;
        }
        var settings = new FocusGuardSettings(GuardEnabled.IsChecked == true, GuardBrowsers.IsChecked == true,
            FocusGuardSettings.ParseApps(AppNamesBox.Text),
            PauseWhenAway.IsChecked == true ? FocusGuardSettings.DefaultAwayMinutes : 0,
            FocusGuardSettings.ParseTitles(AllowedTitlesBox.Text));
        if (settings is { Enabled: true, IncludeBrowsers: false, Apps.Length: 0 })
        {
            SetStatus("Add an app or enable browser tracking.");
            return;
        }
        string? subjectId = ChoiceId(SubjectChoice);
        string? taskId = ChoiceId(TaskChoice);
        await Run(() => game.StartStudyAsync(minutes, settings, subjectId, taskId));
    }

    private bool CanStartWithCategory => categoryCatalog is not null && presetTask is null;

    private void RefreshCategories()
    {
        if (!IsVisible || loadingCategories)
            return;
        if (categoryCatalog is null || game.Latest?.StudyRevision > categoryCatalog.Revision)
            _ = LoadCategories();
        else if (presetTask is not null)
            ApplyCategories(categoryCatalog);
    }

    private async Task LoadCategories()
    {
        loadingCategories = true;
        try
        {
            categoryCatalog = await game.StudyCategoriesAsync();
            ApplyCategories(categoryCatalog);
            UpdateStudyContext();
        }
        catch (ObjectDisposedException) when (!IsVisible)
        {
        }
        catch (Exception)
        {
            if (IsVisible)
                SetStatus("Could not load study subjects and goals.");
        }
        finally
        {
            loadingCategories = false;
            UpdateSetup();
        }
    }

    private void ApplyCategories(StudyCategories data)
    {
        string? requestedId = presetTask?.Id;
        string? taskId = requestedId ?? ChoiceId(TaskChoice);
        StudyTask? requested = requestedId is null ? null :
            data.Tasks.FirstOrDefault(item => item.Id == requestedId && item.CompletedOn is null);
        string? subjectId = requested?.SubjectId ?? presetTask?.SubjectId ?? ChoiceId(SubjectChoice);
        presetTask = null;

        updatingCategories = true;
        var subjects = new List<TimerChoice> { new(null, "No subject", Swatch(-1)) };
        subjects.AddRange(data.Subjects.Select((subject, index) => new TimerChoice(subject.Id, subject.Name, Swatch(index))));
        SubjectChoice.ItemsSource = subjects;
        SubjectChoice.SelectedItem = subjects.Find(item => item.Id == subjectId) ?? subjects[0];
        SubjectChoice.IsEnabled = subjects.Count > 1;
        CategoryNote.Visibility = subjects.Count == 1 ? Visibility.Visible : Visibility.Collapsed;
        ApplyTasks(data, taskId);
        updatingCategories = false;

        if (requestedId is not null && requested is null)
            SetStatus("That task is no longer open. Choose another task or study by subject.");
    }

    private void OnSubjectChanged(object sender, SelectionChangedEventArgs args)
    {
        if (!updatingCategories && categoryCatalog is { } data)
            ApplyTasks(data, taskId: null);
    }

    private void ApplyTasks(StudyCategories data, string? taskId)
    {
        string? subjectId = ChoiceId(SubjectChoice);
        string emptyChoice = subjectId is null && data.Subjects.Count > 0 ? "Choose a subject first" : "No task or goal";
        Brush subjectSwatch = (SubjectChoice.SelectedItem as TimerChoice)?.Swatch ?? Swatch(-1);
        var tasks = new List<TimerChoice> { new(null, emptyChoice, Swatch(-1)) };
        tasks.AddRange(data.Tasks
            .Where(task => task.SubjectId == subjectId && task.CompletedOn is null)
            .Select(task => new TimerChoice(task.Id, task.Title, subjectSwatch)));
        TaskChoice.ItemsSource = tasks;
        TaskChoice.SelectedItem = tasks.Find(item => item.Id == taskId) ?? tasks[0];
        TaskChoice.IsEnabled = tasks.Count > 1;
    }

    private void UpdateStudyContext()
    {
        string? label = null;
        if (session is { } active && categoryCatalog is { } data)
        {
            string? subject = data.Subjects.FirstOrDefault(item => item.Id == active.StudySubjectId)?.Name;
            string? task = data.Tasks.FirstOrDefault(item => item.Id == active.StudyTaskId)?.Title;
            label = subject is not null && task is not null ? $"{subject} · {task}" : subject ?? task;
        }
        StudyContext.Text = label ?? "";
        StudyContext.Visibility = label is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private static string? ChoiceId(ComboBox choice) => (choice.SelectedItem as TimerChoice)?.Id;

    private sealed record TimerChoice(string? Id, string Label, Brush Swatch);

    private static Brush Swatch(int index)
    {
        var brush = new SolidColorBrush(PanelPalette.Subject(index));
        brush.Freeze();
        return brush;
    }

    private async void OnEnd(object sender, RoutedEventArgs args)
    {
        if (!busy && session is { } active)
        {
            confirmCancel = false;
            await Run(() => game.ExecuteAsync(new SaveFocus(active.Id)));
        }
    }

    private async void OnDiscard(object sender, RoutedEventArgs args)
    {
        if (busy || session is not { } active)
            return;
        if (!confirmCancel)
        {
            confirmCancel = true;
            DiscardButton.Content = "Confirm discard";
            SetStatus("Discarding removes this session’s study time and reward.");
            return;
        }
        await Run(() => game.ExecuteAsync(new CancelFocus(active.Id)));
    }

    private async Task Run(Func<Task<CommandResult>> action)
    {
        busy = true;
        StartButton.IsEnabled = false;
        EndButton.IsEnabled = false;
        DiscardButton.IsEnabled = false;
        UpdateBreakAction();
        SetStatus("");
        try
        {
            CommandResult result = await action();
            if (game.Latest is { } snapshot)
                Render(snapshot);
            if (!result.Success)
                SetStatus(Text.Error(result.Code));
        }
        catch (ObjectDisposedException) when (!IsVisible)
        {
        }
        catch (Exception)
        {
            SetStatus("Could not update the study timer. Try again.");
        }
        finally
        {
            busy = false;
            EndButton.IsEnabled = true;
            DiscardButton.IsEnabled = true;
            UpdateSetup();
            UpdateBreakAction();
        }
    }

    private void SetStatus(string text)
    {
        StatusNote.Text = text;
        StatusNote.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private static string RewardLabel(Coins coins) => coins == default ? "30-minute minimum not reached" : Text.Price(coins);

    private void ApplyFlameStage(StudyTimerProgress? progress, bool resting)
    {
        int stage = StudyFlame.StageFor(progress?.TodayMilliseconds ?? 0);
        if (FullFlame.Source is not null && flameStage == stage && restingFlame == resting)
            return;
        flameStage = stage;
        if (restingFlame != resting)
            flameFrame = 0;
        restingFlame = resting;
        animation.Interval = StudyFlame.FrameInterval(resting);
        ClockFace.Foreground = StudyFlame.ClockBrush(stage, resting);
        AutomationProperties.SetName(FullFlame, StudyFlame.MascotName(stage, resting));
        DrawFlame();
    }

    private void RenderMedal(StudyTimerProgress? progress)
    {
        int count = progress?.CurrentStreak ?? 0;
        int milestone = progress?.HighestMilestone ?? 0;
        if (medal == (count, milestone))
            return;
        medal = (count, milestone);
        Medal.Source = StudyStreakMedal.Draw(count, milestone);
        string label = $"Current streak: {count} {(count == 1 ? "day" : "days")}";
        AutomationProperties.SetName(Medal, label);
        Medal.ToolTip = milestone == 0 ? label : $"{label}\nHighest milestone unlocked: {milestone} days";
    }

    private void DrawFlame() => FullFlame.Source = StudyFlame.Image(flameStage, flameFrame, restingFlame);

    public void SetPresentationAvailable(bool available)
    {
        canPresent = available;
        RefreshPresentation();
    }

    public void SetWindowMinimized(bool minimized)
    {
        windowMinimized = minimized;
        RefreshPresentation();
    }

    private void RefreshPresentation()
    {
        if (IsVisible && canPresent && !windowMinimized && game.Latest is { } snapshot)
            Render(snapshot);
        else
            UpdateAnimation();
    }

    private void UpdateAnimation()
    {
        if (IsVisible && canPresent && !windowMinimized && SystemParameters.ClientAreaAnimation && session?.GuardPaused != true)
            animation.Start();
        else
        {
            animation.Stop();
            flameFrame = 0;
            DrawFlame();
        }
    }

    private void OnMotionPreference(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
            _ = Dispatcher.BeginInvoke(UpdateAnimation);
    }
}
