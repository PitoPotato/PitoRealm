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
    private static readonly ConditionalWeakTable<GameService, StudyTimerWindow> Windows = new();
    private readonly GameService game;
    private readonly Action showStudy;
    private readonly Action showSettings;
    private readonly DispatcherTimer animation;
    private StripPlacement placement = new();
    private Native.POINT? miniPosition;
    private FocusView? session;
    private string? resultId;
    private string status = "";
    private bool busy;
    private bool canPresent = true;
    private bool confirmCancel;
    private int? duration = 30;
    private int flameStage;
    private int flameFrame;
    private bool restingFlame;
    private (int Count, int Milestone)? medal;

    private StudyTimerWindow(GameService game, Action showStudy, Action showSettings)
    {
        this.game = game;
        this.showStudy = showStudy;
        this.showSettings = showSettings;
        InitializeComponent();
        Icon = TrayIcon.WindowIcon();
        animation = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = StudyFlame.FrameInterval };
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
            resultId = last.Id;
            status = last.Status switch
            {
                FocusStatus.Completed when last.SavedEarly => "Session saved early",
                FocusStatus.Completed => "Session complete",
                FocusStatus.Cancelled => "Canceled",
                FocusStatus.Interrupted => "Interrupted",
                _ => ""
            };
        }

        bool resting = session?.StudyBreak?.IsResting == true;
        bool waiting = session?.StudyBreak?.AwaitingResume == true;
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
            MiniClock.Foreground = StudyFlame.ClockBrush(flameStage, restingFlame);
            AutomationProperties.SetName(MiniFlame, StudyFlame.MascotName(flameStage, restingFlame));
            DrawFlame();
        }
        RenderMedal(snapshot?.StudyTimer);
        UpdateAnimation();

        MiniProgress.Visibility = session is { IsStopwatch: false } ? Visibility.Visible : Visibility.Collapsed;
        if (session is { IsStopwatch: false } countdown)
            MiniProgress.Value = countdown.ElapsedMilliseconds / (countdown.TargetMinutes * 60_000.0);

        string label = status.Length > 0 ? status : waiting ? "Break ended · ready to resume" :
            resting ? "On a break · study paused" :
            session?.GuardPaused == true ? "Paused · focus guard" :
            session?.StudyBreak is { Mode: StudyBreakMode.Fixed, UntilNextMilliseconds: { } next } ?
                $"Next break in {Text.Clock(next)}" :
            session?.StudyBreak is { Mode: StudyBreakMode.Accumulate, UntilNextMilliseconds: { } credit } ?
                $"Next break credit in {Text.Clock(credit)}" :
            session is { IsStopwatch: true } ? "Studying · stopwatch" :
            session is not null ? "Study time remaining" : duration is null ? "Stopwatch ready" : "Countdown ready";
        if (MiniStatus.Text != label)
            MiniStatus.Text = label;
        MiniStatus.ToolTip = label;
        if (session is { } current && (!current.IsStopwatch || resting))
        {
            MiniDetail.Text = StudyTimerDisplay.Progress(current);
            MiniDetail.Visibility = Visibility.Visible;
        }
        else
            MiniDetail.Visibility = Visibility.Collapsed;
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
        if (session?.StudyBreak is { Mode: StudyBreakMode.Accumulate, PausesStudy: false })
        {
            if (snapshot is { StudyBreakBankMilliseconds: > 0 })
                BreakAction.Content = $"Take break · {Text.Clock(snapshot.StudyBreakBankMilliseconds)}";
            else
                BreakAction.Visibility = Visibility.Collapsed;
        }
        MiniAction.Style = BreakAction.Visibility == Visibility.Collapsed
            ? (Style)FindResource("PrimaryButton") : (Style)FindResource(typeof(Button));
    }

    private async void OnMiniAction(object sender, RoutedEventArgs args)
    {
        if (busy)
            return;
        if (session is not { } active)
        {
            await Run(() => game.StartStudyAsync(duration, game.FocusSettings, null, null));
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
