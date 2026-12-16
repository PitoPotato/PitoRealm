using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using PitoRealm.Core;
using PitoRealm.Desktop;

namespace PitoRealm.Portable;

internal sealed partial class MainWindow : Window
{
    private readonly LaunchOptions launch;
    private readonly PitoRealmEngine engine;
    private readonly Action<int> shutdown;
    private readonly SystemGameClock clock = new();
    private readonly StreetImage scene = new();
    private readonly DispatcherTimer update = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer animation = new() { Interval = TimeSpan.FromMilliseconds(125) };
    private readonly Dictionary<string, Bitmap> flames = new();
    private ScheduledCitySnapshot scheduled;
    private CitySnapshot city = null!;
    private DateTimeOffset lastTick;
    private Window? mini;
    private TextBlock? miniClock;
    private TextBlock? miniPhase;
    private Button? miniBreak;
    private Button? miniSave;
    private long studyRevision = -1;
    private DateOnly studyDay;
    private bool changingStudyChoices;
    private bool confirmingExit;
    private bool allowClose;
    private bool stopping;

    public MainWindow(LaunchOptions launch, Action<int> shutdown)
    {
        this.launch = launch;
        this.shutdown = shutdown;
        InitializeComponent();
        if (launch.Profile != CityProfile.Live)
            DemoSave.EnsureCreated(launch.Engine, launch.Profile);
        engine = new PitoRealmEngine(launch.Engine, clock);
        try
        {
            ProfileText.Text = launch.Profile switch
            {
                CityProfile.SmallDemo => "Demo city",
                CityProfile.LargeDemo => "Large demo",
                _ => string.Empty
            };
            Preset30.Click += (_, _) => StartStudy(30);
            Preset60.Click += (_, _) => StartStudy(60);
            Preset180.Click += (_, _) => StartStudy(180);
            StopwatchButton.Click += (_, _) => StartStudy(null);
            StartCustom.Click += (_, _) => StartStudy((int)(CustomMinutes.Value ?? 45));
            BreakButton.Click += (_, _) => ChangeBreak();
            SaveSession.Click += (_, _) => SaveActive();
            DiscardSession.Click += async (_, _) =>
            {
                if (city.ActiveFocus is { } focus &&
                    await Confirm("Discard session?", "The time from this session will be lost.", "Discard") &&
                    city.ActiveFocus?.Id == focus.Id)
                    Run(new CancelFocus(focus.Id));
            };
            MiniButton.Click += (_, _) => ShowMini();
            FocusSubject.SelectionChanged += (_, _) =>
            {
                if (changingStudyChoices) return;
                FillTaskChoices();
                SwitchFocus();
            };
            FocusTask.SelectionChanged += (_, _) =>
            {
                if (!changingStudyChoices) SwitchFocus();
            };

            Street.Source = scene.Bitmap;
            Street.PointerPressed += PickStreetPlot;
            Refresh(interaction: true, cityChanged: true);
            BuildSettings();

            update.Tick += (_, _) => Tick();
            animation.Tick += (_, _) =>
            {
                if (WindowState != WindowState.Minimized) DrawStreet();
            };
            Opened += (_, _) =>
            {
                lastTick = clock.UtcNow;
                update.Start();
                animation.Start();
                if (launch.Mini) ShowMini();
                if (launch.Smoke) DispatcherTimer.RunOnce(Smoke, TimeSpan.FromMilliseconds(700));
            };
            Closing += OnClosing;
            Closed += (_, _) => DisposeSession();
        }
        catch
        {
            DisposeSession();
            throw;
        }
    }

    private void Tick()
    {
        if (stopping) return;
        try
        {
            DateTimeOffset now = clock.UtcNow;
            TimeSpan awake = clock.AwakeTime;
            bool resumed = now - lastTick > TimeSpan.FromSeconds(3);
            lastTick = now;
            if (resumed || scheduled.WakeAfter is { } delay && awake - scheduled.AwakeAt >= delay)
                Refresh();
            else
            {
                city = scheduled.Project(now, awake);
                UpdateClock();
                RefreshResources();
            }
            if (studyDay != StudyRules.LocalDay(now))
                RefreshStudy();
        }
        catch (Exception error)
        {
            update.Stop();
            StatusText.Text = $"PitoRealm stopped updating the city. Reopen the app to resume. {error.Message}";
        }
    }

    private void DrawStreet()
    {
        scene.Draw(city);
        Street.InvalidateVisual();
    }

    private void Refresh(bool interaction = false, bool cityChanged = false)
    {
        CitySnapshot? previous = city;
        scheduled = engine.GetScheduledSnapshot(interaction);
        city = scheduled.City;
        WalletText.Text = Wallet(city.Wallet);
        UpdateClock();
        if (cityChanged || CityLayoutChanged(previous, city)) RenderCity();
        else RefreshResources();
        if (studyRevision != city.StudyRevision) RefreshStudy();
    }

    private bool Run(GameCommand command)
    {
        try
        {
            CommandResult result = engine.Execute(command, Guid.NewGuid().ToString("N"));
            bool cityCommand = command is not (StudyCommand or StartStudySession or SwitchStudySubject or
                ConfigureStudyBreaks or BeginStudyBreak or EndStudyBreak or CancelFocus);
            Refresh(cityChanged: cityCommand);
            StatusText.Text = result.Success ? string.Empty : PitoRealm.Desktop.Text.Error(result.Code);
            return result.Success;
        }
        catch (Exception error)
        {
            StatusText.Text = error.Message;
            return false;
        }
    }


    private void StartStudy(int? minutes) => Run(new StartStudySession(minutes)
    {
        StudySubjectId = SelectedId(FocusSubject),
        StudyTaskId = SelectedId(FocusTask),
        Breaks = city.BreakSettings ?? StudyBreakSettings.Default
    });

    private void SwitchFocus()
    {
        if (city.ActiveFocus is { } focus)
            Run(new SwitchStudySubject(focus.Id)
            {
                StudySubjectId = SelectedId(FocusSubject),
                StudyTaskId = SelectedId(FocusTask)
            });
    }

    private void ChangeBreak()
    {
        if (city.ActiveFocus is not { } focus) return;
        Run(focus.StudyBreak?.PausesStudy == true ? new EndStudyBreak(focus.Id) : new BeginStudyBreak(focus.Id));
    }

    private void SaveActive()
    {
        if (city.ActiveFocus is { } focus) Run(new SaveFocus(focus.Id));
    }

    private void UpdateClock()
    {
        FocusView? focus = city.ActiveFocus;
        StudyBreakView? rest = focus?.StudyBreak;
        bool paused = rest?.PausesStudy == true;
        TimerText.Text = Clock(paused ? rest!.RemainingMilliseconds : focus?.ClockMilliseconds ?? 0);
        PhaseText.Text = rest switch
        {
            { AwaitingResume: true } => "Break complete · Ready to resume",
            { IsResting: true } => "On a break",
            { Mode: StudyBreakMode.Accumulate } => $"Studying · {Clock(city.StudyBreakBankMilliseconds)} break time saved",
            { UntilNextMilliseconds: { } next } => $"Studying · Next break in {Clock(next)}",
            _ => focus is null ? "Choose a duration or start the stopwatch." : "Studying"
        };
        BreakButton.IsVisible = paused || rest?.Mode == StudyBreakMode.Accumulate;
        BreakButton.IsEnabled = paused || city.StudyBreakBankMilliseconds >= 1000;
        BreakButton.Content = paused ? "Resume study" : "Take break";
        SaveSession.IsVisible = DiscardSession.IsVisible = focus is not null;
        SaveSession.IsEnabled = focus?.ElapsedMilliseconds >= 60_000;
        bool canStart = focus is null;
        Preset30.IsEnabled = Preset60.IsEnabled = Preset180.IsEnabled = StartCustom.IsEnabled =
            StopwatchButton.IsEnabled = CustomMinutes.IsEnabled = canStart;

        string flame = paused ? "Rest" : (city.StudyTimer?.TodayMilliseconds / 60_000 ?? 0) switch
        {
            >= 360 => "White", >= 270 => "Green", >= 180 => "Blue",
            >= 60 => "Purple", >= 30 => "Red", _ => "Yellow"
        };
        if (!flames.TryGetValue(flame, out Bitmap? bitmap))
        {
            using var image = AssetLoader.Open(new Uri($"avares://PitoRealm/Assets/{flame}.png"));
            flames[flame] = bitmap = new Bitmap(image);
        }
        HeaderFlame.Source = bitmap;

        if (miniClock is null) return;
        miniClock.Text = TimerText.Text;
        miniPhase!.Text = PhaseText.Text;
        miniBreak!.IsVisible = BreakButton.IsVisible;
        miniBreak.IsEnabled = BreakButton.IsEnabled;
        miniBreak.Content = BreakButton.Content;
        miniSave!.IsVisible = SaveSession.IsVisible;
        miniSave.IsEnabled = SaveSession.IsEnabled;
    }

    private void ShowMini()
    {
        if (mini is not null)
        {
            mini.Activate();
            return;
        }

        miniClock = Text("00:00", "heading");
        miniPhase = Text("", "muted");
        miniBreak = Button("Take break", ChangeBreak);
        miniSave = Button("Save & end", SaveActive, gold: true);
        mini = new Window
        {
            Title = "PitoRealm Mini Timer",
            SizeToContent = SizeToContent.WidthAndHeight,
            MinWidth = 305,
            MaxWidth = 420,
            CanResize = false,
            Topmost = true,
            Content = Stack(8, new Thickness(16), miniClock, miniPhase,
                Actions(miniBreak, miniSave, Button("Study", () =>
                {
                    WindowState = WindowState.Normal;
                    Tabs.SelectedIndex = 0;
                    Activate();
                })))
        };
        mini.Closed += (_, _) =>
        {
            mini = null;
            miniClock = miniPhase = null;
            miniBreak = miniSave = null;
        };
        UpdateClock();
        mini.Show();
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs args)
    {
        if (allowClose || city.ActiveFocus is not { } focus) return;
        args.Cancel = true;
        if (confirmingExit) return;
        confirmingExit = true;
        try
        {
            bool save = focus.ElapsedMilliseconds >= 60_000;
            if (!await Confirm("Quit PitoRealm?",
                    save ? "Save the time studied and close PitoRealm." : "This session is under one minute and will be discarded.",
                    save ? "Save & quit" : "Discard & quit"))
                return;
            if (city.ActiveFocus?.Id == focus.Id && !Run(save ? new SaveFocus(focus.Id) : new CancelFocus(focus.Id)))
                return;
            allowClose = true;
            Close();
        }
        finally
        {
            confirmingExit = false;
        }
    }

    private Task<bool> Confirm(string title, string message, string approve)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 400,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent = SizeToContent.Height,
            CanResize = false
        };
        dialog.Content = Stack(14, new Thickness(18), Text(message),
            Actions(Button(approve, () => dialog.Close(true), gold: true), Button("Cancel", () => dialog.Close(false))));
        return dialog.ShowDialog<bool>(this);
    }

    private void DisposeSession()
    {
        stopping = true;
        update.Stop();
        animation.Stop();
        mini?.Close();
        scene.Dispose();
        foreach (Bitmap image in flames.Values) image.Dispose();
        engine.Dispose();
    }

    private void Smoke()
    {
        try
        {
            if (Street.Bounds.Width <= 0 || city.World is null || !File.Exists(launch.Engine.DatabasePath))
                throw new InvalidOperationException("The desktop did not render a city.");

            DrawStreet();
            Preset30.RaiseEvent(new(Avalonia.Controls.Button.ClickEvent));
            if (city.ActiveFocus is not { TargetMinutes: 30 } first || !File.Exists(launch.Engine.DatabasePath))
                throw new InvalidOperationException("The focus preset did not start.");

            ShowMini();
            if (mini?.IsVisible != true || miniClock?.Text != TimerText.Text)
                throw new InvalidOperationException("The mini timer did not open.");
            if (!Run(new CancelFocus(first.Id)) || city.ActiveFocus is not null)
                throw new InvalidOperationException("The focus session did not stop.");
            if (!Run(new SaveStudySubject("Release smoke test")) ||
                !engine.GetStudyCategories().Subjects.Any(item => item.Name == "Release smoke test"))
                throw new InvalidOperationException("The desktop did not persist the study subject.");

            Tabs.SelectedIndex = 1;
            if (CityPanel.Children.Count == 0)
                throw new InvalidOperationException("The city management view is empty.");
            Console.WriteLine($"PitoRealm desktop smoke passed on {System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier}.");
            allowClose = true;
            shutdown(0);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            allowClose = true;
            shutdown(1);
        }
    }

    private static TextBlock Text(string value, string? style = null)
    {
        var text = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap };
        if (style is not null) text.Classes.Add(style);
        return text;
    }

    private static Button Button(string name, Action action, bool gold = false, bool enabled = true)
    {
        var button = new Button { Content = name, IsEnabled = enabled };
        if (gold) button.Classes.Add("gold");
        button.Click += (_, _) => action();
        return button;
    }

    private static StackPanel Stack(double spacing, Thickness margin, params Control[] children)
    {
        var panel = new StackPanel { Spacing = spacing, Margin = margin };
        foreach (Control child in children) panel.Children.Add(child);
        return panel;
    }

    private static WrapPanel Actions(params Control[] items)
    {
        var panel = new WrapPanel { Orientation = Orientation.Horizontal, ItemSpacing = 8, LineSpacing = 6 };
        foreach (Control item in items) panel.Children.Add(item);
        return panel;
    }

    private static Border Card(params Control[] content) => new()
    {
        Classes = { "card" },
        Child = Stack(9, default, content)
    };

    private static string Clock(long milliseconds) => PitoRealm.Desktop.Text.Clock(milliseconds);
    private static string Wallet(Coins coins) => PitoRealm.Desktop.Text.Wallet(coins);
    private static string Price(Coins coins) => PitoRealm.Desktop.Text.Price(coins);
}
