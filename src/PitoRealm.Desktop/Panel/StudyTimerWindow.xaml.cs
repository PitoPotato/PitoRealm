using System.Globalization;
using System.Runtime.CompilerServices;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Threading;
using PitoRealm.Core;
using PitoRealm.Desktop.Wallpaper;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class StudyTimerWindow : Window
{
    private static readonly ConditionalWeakTable<GameService, StudyTimerWindow> Windows = new();
    private const int FullWidth = 414;
    private const int MiniWidth = 232;
    private readonly GameService game;
    private readonly DispatcherTimer animation;
    private StripPlacement placement = new();
    private Native.POINT? miniPosition;
    private DispatcherOperation? pendingPosition;
    private FocusView? session;
    private StudyCategories? categoryCatalog;
    private StudyTask? presetTask;
    private string? resultId;
    private bool built;
    private bool busy;
    private bool confirmCancel;
    private bool mini;
    private bool quickLaunch = true;
    private bool loadingCategories;
    private bool canPresent = true;
    private bool updatingCategories;
    private int flameStage;
    private int flameFrame;
    private (int Count, int Milestone)? medal;
    private string miniResult = "";

    private readonly record struct ExpansionAnchor(int X, int Y, IntPtr Monitor);

    private StudyTimerWindow(GameService game)
    {
        this.game = game;
        InitializeComponent();
        Icon = TrayIcon.WindowIcon();
        animation = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = StudyFlame.FrameInterval
        };
        animation.Tick += (_, _) =>
        {
            flameFrame = (flameFrame + 1) % StudyFlame.FrameCount;
            DrawFlame();
        };
        ApplyFlameStage();
        RenderMedal(null);
        FocusGuardSettings saved = game.FocusSettings;
        GuardEnabled.IsChecked = saved.Enabled;
        GuardBrowsers.IsChecked = saved.IncludeBrowsers;
        AppNamesBox.Text = string.Join(", ", saved.Apps);
        built = true;
        OnGuardChanged(this, new RoutedEventArgs());
        UpdateSetup();
        IsVisibleChanged += OnVisibilityChanged;
        StateChanged += (_, _) => RefreshPresentation();
        Closed += (_, _) =>
        {
            animation.Stop();
            SystemParameters.StaticPropertyChanged -= OnMotionPreference;
            game.Updated -= OnUpdate;
            game.ClockUpdated -= OnUpdate;
            Windows.Remove(game);
        };
    }

    public static void ShowFor(GameService game, StripPlacement placement, bool canPresent, bool openMini = false, StudyTask? task = null)
    {
        StudyTimerWindow window = Windows.GetValue(game, service => new StudyTimerWindow(service));
        window.placement = placement;
        window.canPresent = canPresent;
        if (window.WindowState == WindowState.Minimized)
            window.WindowState = WindowState.Normal;
        window.quickLaunch = openMini;
        if (!openMini && !window.busy && window.session is null && game.Latest?.ActiveFocus is null)
            window.presetTask = task;
        if (openMini != window.mini)
            window.SetMini(openMini);
        if (window.IsVisible)
        {
            window.RefreshCategories();
            window.UpdateSetup();
            window.Activate();
            return;
        }
        bool firstOpen = !window.IsLoaded;
        window.Show();
        if (firstOpen || window.mini)
            window.PositionTimer();
        window.Activate();
        if (window.mini)
            window.MiniAction.Focus();
        else if (window.session is null)
            window.StartButton.Focus();
    }

    public static void SetPresentationAvailable(GameService game, bool available)
    {
        if (!Windows.TryGetValue(game, out StudyTimerWindow? window))
            return;
        window.canPresent = available;
        window.RefreshPresentation();
    }

    public static void UpdateDisplay(GameService game, StripPlacement placement)
    {
        if (!Windows.TryGetValue(game, out StudyTimerWindow? window))
            return;
        window.placement = placement;
        if (window.mini && window.IsVisible)
            window.QueuePosition();
    }

    public static void CloseFor(GameService game)
    {
        if (Windows.TryGetValue(game, out StudyTimerWindow? window))
            window.Close();
    }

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
            if (IsVisible && WindowState != WindowState.Minimized && canPresent)
                Render(game.Latest ?? snapshot);
        });
    }

    private void Render(CitySnapshot snapshot)
    {
        if (session?.Id != snapshot.ActiveFocus?.Id)
            confirmCancel = false;
        session = snapshot.ActiveFocus;
        UpdateStudyContext();
        RefreshCategories();
        RenderMedal(snapshot.StudyTimer);
        int nextStage = StudyFlame.StageFor(snapshot.StudyTimer?.TodayMilliseconds ?? 0);
        if (nextStage != flameStage)
        {
            flameStage = nextStage;
            ApplyFlameStage();
        }
        UpdateAnimation();
        Setup.Visibility = session is null ? Visibility.Visible : Visibility.Collapsed;
        Running.Visibility = session is null ? Visibility.Collapsed : Visibility.Visible;
        TimeProgress.Visibility = session is { IsStopwatch: false } ? Visibility.Visible : Visibility.Collapsed;
        if (session is { } active)
        {
            miniResult = "";
            ClockFace.Text = Text.Clock(active.ClockMilliseconds);
            ClockNote.Text = active.IsStopwatch ? "Study time recorded" : "Time remaining";
            if (!active.IsStopwatch)
                TimeProgress.Value = active.ElapsedMilliseconds / (active.TargetMinutes * 60_000.0);
            string guard = active.GuardPaused ? "Paused · return to studying to resume" :
                active.GuardEnabled ? "Studying · focus guard on" : "Studying";
            if (GuardNote.Text != guard)
                GuardNote.Text = guard;
            RunningReward.Text = active.IsStopwatch ? $"Reward when you stop · {RewardLabel(active.RewardCoins)}" :
                $"Reward on completion · {RewardLabel(active.RewardCoins)}";
            EndButton.Content = active.IsStopwatch ? "Stop and save" : confirmCancel ? "Confirm cancellation" : "Cancel session";
            EndButton.Style = active.IsStopwatch ? (Style)FindResource("PrimaryButton") : (Style)FindResource(typeof(Button));
            UpdateMiniControls();
            return;
        }

        UpdateSetup();
        if (snapshot.LastFocus is not { } last || last.Id == resultId)
            return;
        resultId = last.Id;
        miniResult = last.Status switch
        {
            FocusStatus.Completed => "Session complete",
            FocusStatus.Cancelled => "Canceled",
            FocusStatus.Interrupted => "Interrupted",
            _ => ""
        };
        SetStatus(last.Status switch
        {
            FocusStatus.Completed when last.RewardCoins != default =>
                $"Studied for {Text.Duration(last.ElapsedMilliseconds)} · earned {Text.Price(last.RewardCoins)}.",
            FocusStatus.Completed => $"Studied for {Text.Duration(last.ElapsedMilliseconds)} · saved to your history.",
            FocusStatus.Cancelled => "Session canceled.",
            FocusStatus.Interrupted => "Closing the app interrupted the previous session.",
            _ => ""
        });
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
        CountdownSetup.Visibility = stopwatch ? Visibility.Collapsed : Visibility.Visible;
        ClockFace.Text = stopwatch ? "00:00" : minutes is { } duration ? Text.Clock(duration * 60_000L) : "--:--";
        ClockNote.Text = stopwatch ? "Stop the timer when you're done" : "Finish the countdown to save your study time";
        SessionReward.Text = stopwatch
            ? "Rewards on stop: 3 hours → gold, 60 min → silver, 30 min → copper."
            : minutes is { } target ? $"Reward · {RewardLabel(Rules.FocusEarnings(target))}"
            : $"Enter {Rules.MinimumFocusMinutes} to {Rules.MaximumFocusMinutes} minutes.";
        StartButton.Content = stopwatch ? "Start stopwatch" : minutes is null ? "Start" : $"Start {minutes} min";
        StartButton.IsEnabled = !busy && CanStartWithCategory && (stopwatch || minutes.HasValue);
        UpdateMiniControls();
    }

    private void OnGuardChanged(object sender, RoutedEventArgs args)
    {
        if (built)
            GuardOptions.Visibility = GuardEnabled.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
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
            FocusGuardSettings.ParseApps(AppNamesBox.Text));
        if (settings is { Enabled: true, IncludeBrowsers: false, Apps.Length: 0 })
        {
            SetStatus("Add an app or enable browser tracking.");
            return;
        }
        miniResult = "";
        string? subjectId = quickLaunch ? null : ChoiceId(SubjectChoice);
        string? taskId = quickLaunch ? null : ChoiceId(TaskChoice);
        await Run(() => game.StartStudyAsync(minutes, settings, subjectId, taskId));
    }

    private bool CanStartWithCategory => quickLaunch || categoryCatalog is not null && presetTask is null;

    private void RefreshCategories()
    {
        if (!IsVisible || mini && quickLaunch || loadingCategories)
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
        StudyTask? requested = requestedId is null ? null : data.Tasks.FirstOrDefault(item => item.Id == requestedId && item.CompletedOn is null);
        string? subjectId = requested?.SubjectId ?? presetTask?.SubjectId ?? ChoiceId(SubjectChoice);
        presetTask = null;

        updatingCategories = true;
        var subjects = new List<TimerChoice> { new(null, "No subject") };
        subjects.AddRange(data.Subjects.Select(subject => new TimerChoice(subject.Id, subject.Name)));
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
        var tasks = new List<TimerChoice> { new(null, emptyChoice) };
        tasks.AddRange(data.Tasks.Where(task => task.SubjectId == subjectId && task.CompletedOn is null)
            .Select(task => new TimerChoice(task.Id, task.Title)));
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

    private sealed record TimerChoice(string? Id, string Label);

    private async void OnEnd(object sender, RoutedEventArgs args) => await EndSession();

    private async Task EndSession()
    {
        if (busy || session is not { } active)
            return;
        if (!active.IsStopwatch && !confirmCancel)
        {
            confirmCancel = true;
            EndButton.Content = "Confirm cancellation";
            SetStatus("Canceling discards this session’s study time and reward.");
            return;
        }
        await Run(() => game.ExecuteAsync(active.IsStopwatch ? new StopFocus(active.Id) : new CancelFocus(active.Id)));
    }

    private async Task Run(Func<Task<CommandResult>> action)
    {
        busy = true;
        StartButton.IsEnabled = false;
        EndButton.IsEnabled = false;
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
        finally
        {
            busy = false;
            EndButton.IsEnabled = true;
            UpdateSetup();
            UpdateMiniControls();
        }
    }

    private void SetStatus(string text)
    {
        StatusNote.Text = text;
        StatusNote.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        UpdateMiniControls();
    }

    private static string RewardLabel(Coins coins) => coins == default ? "30-minute minimum not reached" : Text.Price(coins);

    private void OnHide(object sender, RoutedEventArgs args) => Hide();

    private void OnKeyDown(object sender, System.Windows.Input.KeyEventArgs args)
    {
        if (args.Key == Key.M && Keyboard.Modifiers == ModifierKeys.Control)
        {
            args.Handled = true;
            SetMini(!mini);
        }
        else if (args.Key == Key.Escape)
        {
            args.Handled = true;
            Hide();
        }
    }

    private void OnDragHeader(object sender, MouseButtonEventArgs args)
    {
        if (!args.Handled && args.LeftButton == MouseButtonState.Pressed)
            DragMove();
    }

    private void OnMini(object sender, RoutedEventArgs args) => SetMini(true);

    private void OnExpand(object sender, RoutedEventArgs args) => SetMini(false);

    private void SetMini(bool value)
    {
        ExpansionAnchor? anchor = null;
        if (mini && !value && IsVisible)
        {
            IntPtr handle = new WindowInteropHelper(this).Handle;
            if (Native.GetWindowRect(handle, out Native.RECT bounds))
                anchor = new(bounds.Left, bounds.Top, Native.MonitorFromWindow(handle, Native.MONITOR_DEFAULTTONEAREST));
        }
        mini = value;
        if (!mini)
            quickLaunch = false;
        Width = mini ? MiniWidth : FullWidth;
        FullTimer.Visibility = mini ? Visibility.Collapsed : Visibility.Visible;
        MiniTimer.Visibility = mini ? Visibility.Visible : Visibility.Collapsed;
        if (mini)
            MiniAction.Focus();
        else if (session is null)
            StartButton.Focus();
        else
            EndButton.Focus();
        RefreshCategories();
        UpdateSetup();
        QueuePosition(anchor);
    }

    private async void OnMiniAction(object sender, RoutedEventArgs e)
    {
        if (session is null)
            await StartSession();
        else
            await EndSession();
    }

    private void UpdateMiniControls()
    {
        MiniAction.IsEnabled = !busy && (session is not null || StartButton.IsEnabled);
        MiniAction.Content = session switch
        {
            { IsStopwatch: true } => "Save",
            not null => confirmCancel ? "Confirm" : "Cancel",
            _ => "Start"
        };
        AutomationProperties.SetName(MiniAction, session is null ? (string)StartButton.Content : (string)EndButton.Content);
        string status = confirmCancel ? "Cancel session?" : session?.GuardPaused == true ? "Paused · Focus guard" :
            session is null && miniResult.Length > 0 ? miniResult :
            StatusNote.Visibility == Visibility.Visible ? "Open full timer for details" :
            session is not null ? session.IsStopwatch ? "Stopwatch running" : "Time remaining" :
            StopwatchMode.IsChecked == true ? "Stopwatch · Ready" : "Countdown · Ready";
        if (MiniStatus.Text != status)
            MiniStatus.Text = status;
        AutomationProperties.SetName(MiniClock, $"{(session?.IsStopwatch == true ? "Study time" : "Countdown")}: {ClockFace.Text}");
    }

    private void ApplyFlameStage()
    {
        var accent = new SolidColorBrush(StudyFlame.Accent(flameStage));
        accent.Freeze();
        ClockFace.Foreground = MiniClock.Foreground = accent;
        string name = $"{StudyFlame.Name(flameStage)} study flame";
        AutomationProperties.SetName(FullFlame, name);
        AutomationProperties.SetName(MiniFlame, name);
        DrawFlame();
    }

    private void RenderMedal(StudyTimerProgress? progress)
    {
        int count = progress?.CurrentStreak ?? 0;
        int milestone = progress?.HighestMilestone ?? 0;
        if (medal == (count, milestone))
            return;
        medal = (count, milestone);
        Brush frame = milestone == 0 ? (Brush)FindResource("PanelBorder") : StudyStreakMedal.FrameBrush(milestone);
        MiniFrame.BorderBrush = MiniActionFrame.BorderBrush = frame;
        MiniFrame.BorderThickness = new Thickness(milestone >= StudyRules.MiniFrameMilestone ? 2 : 1);
        MiniMedal.Source = StudyStreakMedal.Draw(count, milestone);
        string label = $"Current streak: {count} {(count == 1 ? "day" : "days")}";
        AutomationProperties.SetName(MiniMedal, label);
        MiniMedal.ToolTip = milestone == 0 ? label : $"{label}\nHighest milestone unlocked: {milestone} {(milestone == 1 ? "day" : "days")}";
    }

    private void DrawFlame() => FullFlame.Source = MiniFlame.Source = StudyFlame.Image(flameStage, flameFrame);

    private void RefreshPresentation()
    {
        if (IsVisible && WindowState != WindowState.Minimized && canPresent && game.Latest is { } current)
            Render(current);
        else
            UpdateAnimation();
    }

    private void UpdateAnimation()
    {
        if (IsVisible && WindowState != WindowState.Minimized && canPresent &&
            SystemParameters.ClientAreaAnimation && session?.GuardPaused != true)
            animation.Start();
        else
        {
            animation.Stop();
            if (flameFrame != 0)
            {
                flameFrame = 0;
                DrawFlame();
            }
        }
    }

    private void OnMotionPreference(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
            _ = Dispatcher.BeginInvoke(UpdateAnimation);
    }

    private void OnDragMini(object sender, MouseButtonEventArgs args)
    {
        if (args.Handled || args.LeftButton != MouseButtonState.Pressed)
            return;
        IntPtr handle = new WindowInteropHelper(this).Handle;
        if (!Native.GetWindowRect(handle, out Native.RECT before))
            return;
        args.Handled = true;
        DragMove();
        if (Native.GetWindowRect(handle, out Native.RECT after) && (after.Left != before.Left || after.Top != before.Top))
            miniPosition = new Native.POINT { X = after.Left, Y = after.Top };
    }

    private void QueuePosition(ExpansionAnchor? anchor = null)
    {
        pendingPosition?.Abort();
        pendingPosition = Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => PositionTimer(anchor));
    }

    private void PositionTimer(ExpansionAnchor? anchor = null)
    {
        if (!IsVisible)
            return;
        IReadOnlyList<Display> displays = Display.List();
        if (Display.Find(placement.Monitor, displays) is not { } stripDisplay)
            return;
        Display display = anchor is { } source
            ? displays.FirstOrDefault(candidate => candidate.Handle == source.Monitor) ?? stripDisplay
            : stripDisplay;
        SceneLayout layout = SceneLayout.For(IntPtr.Zero, placement with { Monitor = display.Device });
        Native.RECT work = display.Work;
        int safeBottom = work.Bottom - (!placement.Hidden && display.Handle == stripDisplay.Handle ? layout.Height : 0);
        MaxHeight = Math.Clamp((safeBottom - work.Top) / layout.DpiScale - 20, 200, 754);
        UpdateLayout();
        IntPtr handle = new WindowInteropHelper(this).Handle;
        if (!Native.GetWindowRect(handle, out Native.RECT bounds))
            return;
        int x;
        int y;
        int width = (int)Math.Round(Width * layout.DpiScale);
        if (mini)
        {
            if (miniPosition is { } point && displays.Any(d =>
                point.X + 60 >= d.Work.Left && point.X + 28 < d.Work.Right &&
                point.Y + 30 >= d.Work.Top && point.Y + 24 < d.Work.Bottom))
                (x, y) = (point.X, point.Y);
            else
                (x, y) = (work.Left + (work.Right - work.Left - width) / 2, work.Top + (int)Math.Round(12 * layout.DpiScale));
        }
        else if (anchor is { } origin)
        {
            int height = bounds.Bottom - bounds.Top;
            x = Math.Clamp(origin.X, work.Left, Math.Max(work.Left, work.Right - width));
            y = Math.Clamp(origin.Y, work.Top, Math.Max(work.Top, safeBottom - height));
        }
        else
        {
            int margin = (int)Math.Round(12 * layout.DpiScale);
            x = Math.Max(work.Left + margin, work.Right - width - margin);
            y = Math.Max(work.Top + margin, safeBottom - (bounds.Bottom - bounds.Top) - margin);
        }
        Native.SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0,
            Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
    }
}
