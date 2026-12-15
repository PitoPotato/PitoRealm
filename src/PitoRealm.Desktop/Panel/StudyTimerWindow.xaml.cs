using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using PitoRealm.Core;
using PitoRealm.Desktop.Wallpaper;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class StudyTimerWindow : Window
{
    private const long BreakNoticeMilliseconds = 5 * 60_000;
    private static readonly ConditionalWeakTable<GameService, StudyTimerWindow> Windows = new();
    private readonly GameService game;
    private readonly Action showStudy;
    private readonly Action showSettings;
    private readonly DispatcherTimer animation;
    private StripPlacement placement = new();
    private Native.POINT? miniPosition;
    private FocusView? session;
    private string? resultId;
    private bool renderedOnce;
    private bool breakNeedsAnswer;
    private string status = "";
    private bool busy;
    private bool canPresent = true;
    private bool confirmCancel;
    private int? duration = 30;
    private int flameStage;
    private int flameFrame;
    private bool restingFlame;
    private (int Count, int Milestone)? medal;
    private StudyCategories? categories;
    private bool loadingCategories;
    // What the next session studies. Starts from the last session's choice.
    private (string? Subject, string? Task)? nextChoice;

    private StudyTimerWindow(GameService game, Action showStudy, Action showSettings)
    {
        this.game = game;
        this.showStudy = showStudy;
        this.showSettings = showSettings;
        InitializeComponent();
        Icon = TrayIcon.WindowIcon();
        animation = new DispatcherTimer(DispatcherPriority.Background, Dispatcher);
        animation.Tick += (_, _) =>
        {
            flameFrame = StudyFlame.NextFrame(flameFrame, restingFlame);
            DrawFlame();
        };
        RenderMedal(null);
        Render(game.Latest);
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

    public static void ShowFor(GameService game, StripPlacement placement, bool canPresent, Action showStudy, Action showSettings)
    {
        StudyTimerWindow window = Windows.GetValue(game, service => new StudyTimerWindow(service, showStudy, showSettings));
        window.placement = placement;
        window.canPresent = canPresent;
        if (window.WindowState == WindowState.Minimized)
            window.WindowState = WindowState.Normal;
        if (!window.IsVisible)
        {
            window.Show();
            window.PositionTimer();
        }
        window.Activate();
        window.MiniAction.Focus();
    }

    public static void SetPresentationAvailable(GameService game, bool available)
    {
        if (Windows.TryGetValue(game, out StudyTimerWindow? window))
        {
            window.canPresent = available;
            window.RefreshPresentation();
        }
    }

    private void RefreshPresentation()
    {
        if (IsVisible && WindowState != WindowState.Minimized && canPresent)
            Render(game.Latest);
        else
            UpdateAnimation();
    }

    public static void UpdateDisplay(GameService game, StripPlacement placement)
    {
        if (!Windows.TryGetValue(game, out StudyTimerWindow? window))
            return;
        window.placement = placement;
        if (window.IsVisible)
            window.PositionTimer();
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
            categories = null;
            Render(game.Latest);
        }
        else
        {
            game.Updated -= OnUpdate;
            game.ClockUpdated -= OnUpdate;
            SystemParameters.StaticPropertyChanged -= OnMotionPreference;
            animation.Stop();
            Options.IsOpen = false;
            if (confirmCancel)
                status = "";
            confirmCancel = false;
        }
    }

    private void OnUpdate(CitySnapshot snapshot) => _ = Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
    {
        if (IsVisible && WindowState != WindowState.Minimized && canPresent)
            Render(game.Latest ?? snapshot);
    });

    private void Render(CitySnapshot? snapshot)
    {
        if (session?.Id != snapshot?.ActiveFocus?.Id || session?.StudyBreak?.Phase != snapshot?.ActiveFocus?.StudyBreak?.Phase)
        {
            confirmCancel = false;
            status = "";
        }
        session = snapshot?.ActiveFocus;
        if (session is null && snapshot?.LastFocus is { } last && last.Id != resultId)
        {
            // The first result the timer sees is old news; later ones just happened.
            if (renderedOnce && last.Status == FocusStatus.Completed)
                Celebration.CoinBurst(MiniRoot, last.RewardCoins);
            resultId = last.Id;
            status = last.Status switch
            {
                FocusStatus.Completed when last.SavedEarly => "Session saved early",
                FocusStatus.Completed => "Session complete",
                FocusStatus.Cancelled when last.ElapsedMilliseconds < Rules.MinimumSavedStudyTicks / TimeSpan.TicksPerMillisecond =>
                    "Under 1 min · not saved",
                FocusStatus.Cancelled => "Canceled",
                FocusStatus.Interrupted => "Interrupted",
                _ => ""
            };
        }

        renderedOnce = true;
        bool resting = session?.StudyBreak?.IsResting == true;
        bool waiting = session?.StudyBreak?.AwaitingResume == true;
        breakNeedsAnswer = waiting;
        long clock = session is { } active ? StudyTimerDisplay.Clock(active) : duration.GetValueOrDefault() * 60_000L;
        MiniClock.Text = Text.Clock(clock);
        string clockLabel = resting ? "Break time remaining" : session?.IsStopwatch == true ? "Study time" : "Study countdown";
        AutomationProperties.SetName(MiniClock, $"{clockLabel}: {MiniClock.Text}");
        int stage = StudyFlame.StageFor(snapshot?.StudyTimer?.TodayMilliseconds ?? 0);
        bool pausedForBreak = resting || waiting;
        if (MiniFlame.Source is null || flameStage != stage || restingFlame != pausedForBreak)
        {
            flameStage = stage;
            if (restingFlame != pausedForBreak)
                flameFrame = 0;
            restingFlame = pausedForBreak;
            animation.Interval = StudyFlame.FrameInterval(restingFlame);
            MiniClock.Foreground = StudyFlame.ClockBrush(flameStage, restingFlame);
            AutomationProperties.SetName(MiniFlame, StudyFlame.MascotName(flameStage, restingFlame));
            DrawFlame();
        }
        RenderMedal(snapshot?.StudyTimer);
        UpdateAnimation();

        string label = status.Length > 0 ? status : waiting ? "Break ended · ready to resume" :
            resting ? "On a break" :
            session?.AwayPaused == true ? "Paused · away" :
            session?.GuardPaused == true ? "Paused · focus guard" :
            session?.StudyBreak is { Mode: StudyBreakMode.Fixed, UntilNextMilliseconds: > 0 and <= BreakNoticeMilliseconds and var next } ?
                $"Break in {(next + 59_999) / 60_000} min" :
            session is not null ? "" : duration is null ? "Stopwatch ready" : "Countdown ready";
        if (MiniStatus.Text != label)
            MiniStatus.Text = label;
        MiniStatus.Visibility = label.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        RenderSubject(snapshot);
        MiniAction.IsEnabled = !busy;
        MiniAction.Content = session is null ? "Start" : "Save & end";
        AutomationProperties.SetName(MiniAction, session is null ? "Start study" : "Save and end study session");
        QuickLabel.Text = session is null ? "Quick timer" : "Study session";
        QuickChoices.Visibility = QuickStopwatch.Visibility = session is null ? Visibility.Visible : Visibility.Collapsed;
        QuickChoices.IsEnabled = QuickStopwatch.IsEnabled = !busy;
        DiscardSession.Visibility = session is null ? Visibility.Collapsed : Visibility.Visible;
        DiscardSession.Content = confirmCancel ? "Confirm discard" : "Discard session";
        DiscardSession.IsEnabled = !busy;
        StudyTimerDisplay.ConfigureBreakButton(BreakAction, session, snapshot, busy);
        if (session?.StudyBreak is { Mode: StudyBreakMode.Accumulate, PausesStudy: false } &&
            snapshot is not { StudyBreakBankMilliseconds: > 0 })
            BreakAction.Visibility = Visibility.Collapsed;
        MiniAction.Style = BreakAction.Visibility == Visibility.Collapsed
            ? (Style)FindResource("PrimaryButton") : (Style)FindResource(typeof(Button));
        UpdateActions();
    }

    /// <summary>
    /// The buttons fold into a thin edge until the pointer or keyboard is on the timer, while a menu is open,
    /// or while a break that has ended waits for the learner to resume. A break that can merely be taken
    /// (the button is there once the session has earned one) stays folded like the other buttons.
    /// </summary>
    private void UpdateActions()
    {
        bool show = IsMouseOver || IsKeyboardFocusWithin || Options.IsOpen || SubjectMenu.IsOpen || busy ||
                    confirmCancel || breakNeedsAnswer;
        ActionContent.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        MiniActionFrame.Padding = show ? new Thickness(5, 4, 5, 5) : new Thickness(0, 0, 0, 5);
    }

    private void OnPointerChanged(object sender, System.Windows.Input.MouseEventArgs args) => UpdateActions();

    private void OnFocusWithinChanged(object sender, DependencyPropertyChangedEventArgs args) => UpdateActions();

    private (string? Subject, string? Task) CurrentChoice(CitySnapshot? snapshot)
    {
        if (session is { } active)
            return (active.StudySubjectId, active.StudyTaskId);
        if (nextChoice is { } chosen)
            return chosen;
        return snapshot?.LastFocus is { } last ? (last.StudySubjectId, last.StudyTaskId) : (null, null);
    }

    private void RenderSubject(CitySnapshot? snapshot)
    {
        if (categories is null)
            LoadCategories();
        var (subjectId, taskId) = CurrentChoice(snapshot);
        StudySubject? subject = categories?.Subjects.FirstOrDefault(item => item.Id == subjectId);
        StudyTask? task = categories?.Tasks.FirstOrDefault(item => item.Id == taskId && item.CompletedOn is null);
        string text = subject is null ? "No subject" : task is null ? subject.Name : $"{subject.Name} · {task.Title}";
        SubjectText.Text = $"{text} ▾";
        AutomationProperties.SetName(SubjectButton, $"Studying {text}. Choose another subject or task");
        SubjectButton.IsEnabled = !busy && session?.StudyBreak?.IsResting != true;
    }

    private async void LoadCategories()
    {
        if (loadingCategories)
            return;
        loadingCategories = true;
        StudyCategories loaded;
        try
        {
            loaded = await game.StudyCategoriesAsync().ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Study tracking is off for this save: the timer still runs without subjects.
            loaded = new StudyCategories(0, [], []);
        }
        _ = Dispatcher.BeginInvoke(() =>
        {
            categories = loaded;
            loadingCategories = false;
            if (IsVisible)
                RenderSubject(game.Latest);
        });
    }

    private async void OnSubjectButton(object sender, RoutedEventArgs args)
    {
        if (SubjectMenu.IsOpen)
        {
            SubjectMenu.IsOpen = false;
            return;
        }
        try
        {
            categories = await game.StudyCategoriesAsync();
        }
        catch (Exception)
        {
            categories ??= new StudyCategories(0, [], []);
        }
        BuildSubjectChoices();
        SubjectMenu.IsOpen = true;
        UpdateActions();
        if (SubjectChoices.Children.OfType<Button>().FirstOrDefault(button => button.Tag is true) is { } current)
            current.Focus();
        else if (SubjectChoices.Children.OfType<Button>().FirstOrDefault() is { } first)
            first.Focus();
    }

    private void BuildSubjectChoices()
    {
        SubjectChoices.Children.Clear();
        var (subjectId, taskId) = CurrentChoice(game.Latest);
        SubjectChoices.Children.Add(Choice("No subject", null, null, subjectId is null, indent: false));
        foreach (StudySubject subject in categories?.Subjects ?? [])
        {
            SubjectChoices.Children.Add(Choice(subject.Name, subject.Id, null, subjectId == subject.Id && taskId is null, indent: false));
            foreach (StudyTask task in categories!.Tasks.Where(item => item.SubjectId == subject.Id && item.CompletedOn is null))
                SubjectChoices.Children.Add(Choice(task.Title, subject.Id, task.Id, taskId == task.Id, indent: true));
        }
        if (categories?.Subjects.Count is null or 0)
            SubjectChoices.Children.Add(new TextBlock
            {
                Text = "Add subjects and tasks in Study → Plan.", TextWrapping = TextWrapping.Wrap, FontSize = 12,
                Margin = new Thickness(6, 6, 6, 2), Foreground = (System.Windows.Media.Brush)FindResource("PanelMuted")
            });
    }

    private Button Choice(string label, string? subjectId, string? taskId, bool current, bool indent)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = label, TextTrimming = TextTrimming.CharacterEllipsis },
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(indent ? 14 : 0, 0, 0, 2),
            Padding = new Thickness(8, 4, 8, 4),
            FontWeight = indent ? FontWeights.Normal : FontWeights.SemiBold,
            Tag = current
        };
        if (current)
            button.Foreground = (System.Windows.Media.Brush)FindResource("PanelAccent");
        AutomationProperties.SetName(button, indent ? $"Task {label}" : label);
        button.Click += async (_, _) => await Pick(subjectId, taskId);
        return button;
    }

    private async Task Pick(string? subjectId, string? taskId)
    {
        SubjectMenu.IsOpen = false;
        if (session is { } active)
        {
            await Run(() => game.ExecuteAsync(new SwitchStudySubject(active.Id)
            {
                StudySubjectId = taskId is null ? subjectId : null,
                StudyTaskId = taskId
            }));
            return;
        }
        nextChoice = (subjectId, taskId);
        Render(game.Latest);
    }

    private void OnSubjectMenuClosed(object? sender, EventArgs args) => UpdateActions();

    private async void OnMiniAction(object sender, RoutedEventArgs args)
    {
        if (busy)
            return;
        if (session is not { } active)
        {
            var (subjectId, taskId) = CurrentChoice(game.Latest);
            // A task finished or a subject removed since it was picked: start without it rather than fail.
            if (taskId is not null && categories?.Tasks.Any(task => task.Id == taskId && task.CompletedOn is null) != true)
                taskId = null;
            if (subjectId is not null && categories?.Subjects.Any(subject => subject.Id == subjectId) != true)
                subjectId = null;
            await Run(() => game.StartStudyAsync(duration, game.FocusSettings, taskId is null ? subjectId : null, taskId));
            return;
        }
        await Run(() => game.ExecuteAsync(new SaveFocus(active.Id)));
    }

    private async void OnDiscardSession(object sender, RoutedEventArgs args)
    {
        if (busy || session is not { } active)
            return;
        if (!confirmCancel)
        {
            confirmCancel = true;
            status = "Discard all study time for this session?";
            Render(game.Latest);
            return;
        }
        Options.IsOpen = false;
        await Run(() => game.ExecuteAsync(new CancelFocus(active.Id)));
    }

    private async void OnBreakAction(object sender, RoutedEventArgs args)
    {
        if (!busy && StudyTimerDisplay.BreakCommand(session, game.Latest) is { } command)
        {
            confirmCancel = false;
            await Run(() => game.ExecuteAsync(command));
        }
    }

    private async Task Run(Func<Task<CommandResult>> action)
    {
        busy = true;
        status = "";
        Render(game.Latest);
        try
        {
            CommandResult result = await action();
            if (!result.Success)
                status = Text.Error(result.Code);
        }
        catch (ObjectDisposedException) when (!IsVisible)
        {
        }
        catch (Exception)
        {
            status = "Could not update the timer.";
        }
        finally
        {
            busy = false;
            if (IsVisible)
                Render(game.Latest);
        }
    }

    private void OnHide(object sender, RoutedEventArgs args) => Hide();

    private void OnStudy(object sender, RoutedEventArgs args) => OpenStudy();

    private void OpenStudy()
    {
        Hide();
        showStudy();
    }

    private void OnSettings(object sender, RoutedEventArgs args)
    {
        Options.IsOpen = false;
        showSettings();
    }

    private void OnOptions(object sender, RoutedEventArgs args) => Options.IsOpen = !Options.IsOpen;

    private void OnOptionsOpened(object? sender, EventArgs args)
    {
        if (session is null && !busy)
            ((Button)QuickChoices.Children[0]).Focus();
        else
            (DiscardSession.IsEnabled ? DiscardSession : SettingsButton).Focus();
    }

    private void OnOptionsClosed(object? sender, EventArgs args)
    {
        UpdateActions();
        if (!confirmCancel)
            return;
        confirmCancel = false;
        status = "";
        if (IsVisible)
            Render(game.Latest);
    }

    private void OnQuickDuration(object sender, RoutedEventArgs args)
    {
        if (sender is Button { Tag: string minutes })
            duration = int.Parse(minutes, CultureInfo.InvariantCulture);
        else
            duration = null;
        status = "";
        Options.IsOpen = false;
        Render(game.Latest);
        MiniAction.Focus();
    }

    private void OnKeyDown(object sender, System.Windows.Input.KeyEventArgs args)
    {
        if (args.Key == Key.M && Keyboard.Modifiers == ModifierKeys.Control)
        {
            args.Handled = true;
            OpenStudy();
        }
        else if (args.Key == Key.Escape)
        {
            args.Handled = true;
            if (Options.IsOpen)
            {
                Options.IsOpen = false;
                OptionsButton.Focus();
            }
            else
                Hide();
        }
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

    private void DrawFlame() => MiniFlame.Source = StudyFlame.Image(flameStage, flameFrame, restingFlame);

    private void UpdateAnimation()
    {
        if (IsVisible && WindowState != WindowState.Minimized && canPresent && SystemParameters.ClientAreaAnimation && session?.GuardPaused != true)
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

    private void PositionTimer()
    {
        if (!IsVisible)
            return;
        IReadOnlyList<Display> displays = Display.List();
        Display? display = miniPosition is { } point ? displays.FirstOrDefault(d =>
            point.X + 60 >= d.Work.Left && point.X + 28 < d.Work.Right &&
            point.Y + 30 >= d.Work.Top && point.Y + 24 < d.Work.Bottom) : null;
        display ??= Display.Find(placement.Monitor, displays);
        if (display is null)
            return;
        SceneLayout layout = SceneLayout.For(IntPtr.Zero, placement with { Monitor = display.Device });
        Native.RECT work = display.Work;
        int width = (int)Math.Round(Width * layout.DpiScale);
        int x = work.Left + (work.Right - work.Left - width) / 2;
        int y = work.Top + (int)Math.Round(12 * layout.DpiScale);
        IntPtr handle = new WindowInteropHelper(this).Handle;
        if (miniPosition is { } saved && Native.GetWindowRect(handle, out Native.RECT bounds) &&
            saved.X + 60 >= work.Left && saved.X + 28 < work.Right && saved.Y + 30 >= work.Top && saved.Y + 24 < work.Bottom)
        {
            x = Math.Clamp(saved.X, work.Left, Math.Max(work.Left, work.Right - width));
            // Leave space for a break action to appear under the clock while the window is open.
            int height = Math.Max(bounds.Bottom - bounds.Top, (int)Math.Round(260 * layout.DpiScale));
            y = Math.Clamp(saved.Y, work.Top, Math.Max(work.Top, work.Bottom - height));
        }
        Native.SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0,
            Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
    }
}
