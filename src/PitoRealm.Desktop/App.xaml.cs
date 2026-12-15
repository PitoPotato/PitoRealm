using System.Security.Cryptography;
using System.Text;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using Microsoft.Win32;
using PitoRealm.Core;
using PitoRealm.Desktop.Daily;
using PitoRealm.Desktop.Panel;
using PitoRealm.Desktop.Scene;
using PitoRealm.Desktop.Wallpaper;

namespace PitoRealm.Desktop;

/// <summary>
/// Starts the engine and desktop surfaces, then stops them in reverse order.
/// </summary>
public partial class App : Application
{
    private Mutex? instance;
    private Mutex? desktopInstance;
    private EventWaitHandle? showRequest;
    private RegisteredWaitHandle? showWait;
    private GameService? game;
    private SceneWindow? scene;
    private DesktopSession? desktopSession;
    private TrayIcon? tray;
    private Notifier? notifier;
    private DailyTools? daily;
    private ControlPanel? panel;
    private WorkspaceWindow? workspace;
    private Func<WorkspaceWindow>? createWorkspace;
    private StripPlacement placement = new();
    private DemoRaid? demoRaid;
    private bool demoEnabled;
    private bool sawFirstSnapshot;
    private string? lastFocusId;
    private StudyAward? lastStudyAward;
    private DateTimeOffset? lastWorldWarning;
    private bool stopped;
    private int presentationPosted;

    protected override void OnStartup(StartupEventArgs e)
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        base.OnStartup(e);
        LaunchOptions launch;
        try
        {
            launch = LaunchOptions.Parse(e.Args);
        }
        catch (ArgumentException exception)
        {
            MessageBox.Show(exception.Message + "\n\n" + LaunchOptions.Usage, "PitoRealm");
            Shutdown(2);
            return;
        }

        if (launch.PreviewPath is { } preview)
        {
            ScenePreview.Save(preview);
            Shutdown(0);
            return;
        }

#pragma warning disable WPF0001 // Native controls follow the dark pixel palette of the sidebar.
        ThemeMode = ThemeMode.Dark;
#pragma warning restore WPF0001

        // One app per save file. A second launch asks the first one to show its panel.
        string key = @"Local\PitoRealm.Desktop." + Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(Path.GetFullPath(launch.Engine.DatabasePath).ToUpperInvariant())), 0, 8);
        instance = new Mutex(true, key, out bool owner);
        if (!owner)
        {
            if (EventWaitHandle.TryOpenExisting(key + ".show", out EventWaitHandle? signal))
            {
                signal.Set();
                signal.Dispose();
            }
            instance.Dispose();
            instance = null;
            Shutdown(0);
            return;
        }
        // Different saves share the same wallpaper strip and launcher. Switch modes in the tray
        // so only one city owns that space at a time.
        // An isolated home (automated tests) gets its own surface so it can run beside the player's city.
        string surface = @"LocalPitoRealm.Desktop.Surface" + (EngineOptions.HasCustomHome
            ? "." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(EngineOptions.HomeDirectory.ToUpperInvariant())), 0, 8)
            : "");
        desktopInstance = new Mutex(true, surface, out bool desktopOwner);
        if (!desktopOwner)
        {
            desktopInstance.Dispose();
            desktopInstance = null;
            MessageBox.Show("PitoRealm has another city open. Switch cities from the system tray.",
                "PitoRealm", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown(0);
            return;
        }
        showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, key + ".show");
        showWait = ThreadPool.RegisterWaitForSingleObject(showRequest,
            (_, _) => Dispatcher.BeginInvoke(() => ShowPanel()), null, Timeout.Infinite, executeOnlyOnce: false);

        try
        {
            if (launch.Profile != CityProfile.Live)
                DemoSave.EnsureCreated(launch.Engine, launch.Profile);
            game = new GameService(launch.Engine with
            {
                EnableStudyTracking = true,
                ImportStudyHistory = launch.Profile == CityProfile.Live
            });
        }
        catch (IOException exception)
        {
            MessageBox.Show($"Could not open the save: {exception.Message}", "PitoRealm",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            Stop();
            Shutdown(1);
            return;
        }
        catch (InvalidDataException exception)
        {
            MessageBox.Show($"Could not read the save: {exception.Message}", "PitoRealm", MessageBoxButton.OK,
                MessageBoxImage.Error);
            Stop();
            Shutdown(1);
            return;
        }

        string? demoName = launch.Profile switch
        {
            CityProfile.SmallDemo => "Demo",
            CityProfile.LargeDemo => "Large Demo",
            CityProfile.Test => "Test",
            _ => null
        };
        string appName = demoName is null ? "PitoRealm" : $"PitoRealm {demoName}";
        demoEnabled = demoName is not null && !game.UsesUnified;
        if (!game.UsesUnified)
            panel = new ControlPanel(game, demoName, demoEnabled ? ToggleDemoRaid : null);
        string placementPath = PlacementStore.PathFor(launch.Engine.DatabasePath);
        placement = PlacementStore.Load(placementPath);
        scene = new SceneWindow(appName, () => Dispatcher.BeginInvoke(TogglePanel));
        scene.SetPlacement(placement);
        scene.StatusChanged += status => Dispatcher.BeginInvoke(() =>
        {
            panel?.SetSceneStatus(status);
        });
        if (game.UsesUnified)
        {
            GameService cityGame = game;
            SceneWindow cityScene = scene;
            createWorkspace = () => new WorkspaceWindow(cityGame, appName, demoName is not null, cityScene.SetDockState,
                UpdatePlacement, ShowMiniTimer, ShowStudySettings, daily);
            scene.PlotSelected += plot => Dispatcher.BeginInvoke(() =>
            {
                if (!stopped && !placement.Hidden)
                    GetWorkspace()?.ShowCity(plot);
            });
            scene.ControlSelected += control => Dispatcher.BeginInvoke(() =>
            {
                if (stopped || placement.Hidden)
                    return;
                switch (control)
                {
                    case StreetControl.Wallet:
                        GetWorkspace()?.ShowCity(wallet: true);
                        break;
                    case StreetControl.City:
                        TogglePanel();
                        break;
                    case StreetControl.Study:
                        ShowStudy();
                        break;
                    case StreetControl.MiniStudy:
                        ShowMiniTimer();
                        break;
                    case StreetControl.Settings:
                        ShowSettings();
                        break;
                }
            });
        }
        scene.Start();
        desktopSession = new DesktopSession(OnPresentationChanged);
        panel?.SetSceneStatus(scene.Status);
        tray = new TrayIcon(ShowPanel, placement, UpdatePlacement, RequestExit, appName, launch.Profile,
            launch.CanSwitchMode ? SwitchMode : null, game.UsesUnified ? ShowStudy : null,
            game.UsesUnified ? ShowMiniTimer : null,
            game.UsesUnified ? ShowSettings : null);
        // An isolated home (automated tests) must not register anything for the current Windows user.
        notifier = new Notifier(!EngineOptions.HasCustomHome, tray.Notify,
            action => Dispatcher.BeginInvoke(() => OnNotificationAction(action)));
        daily = new DailyTools(game, launch.Engine.DatabasePath,
            launch.Profile == CityProfile.Live && launch.CanSwitchMode && !EngineOptions.HasCustomHome,
            OnHotkey, message => Notify("PitoRealm", message, NotificationAction.OpenCity));

        void UpdatePlacement(StripPlacement next)
        {
            placement = next;
            tray?.SetPlacement(next);
            scene?.SetPlacement(next);
            PlaceSurfaces();
            try
            {
                PlacementStore.Save(placementPath, next);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Notify("PitoRealm", $"Could not save the display settings: {exception.Message}", NotificationAction.OpenCity);
            }
        }

        PlaceSurfaces();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemEvents.TimeChanged += OnSystemTimeChanged;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;

        game.Updated += OnUpdated;
        game.ClockUpdated += QueuePresentation;
        game.Failed += exception => Dispatcher.BeginInvoke(() => Fail(exception));
        game.Start();
        if (launch.OpenMiniTimer)
            ShowMiniTimer();
        else if (!launch.Background && panel is not null)
            ShowPanel();
    }

    private void OnPresentationChanged(bool available)
    {
        scene?.SetPresentationAvailable(available);
        if (game is { } service)
        {
            StudyTimerWindow.SetPresentationAvailable(service, available);
            workspace?.SetPresentationAvailable(available);
            service.SetPresentationAvailable(available);
        }
    }

    private void OnSystemTimeChanged(object? sender, EventArgs e)
    {
        TimeZoneInfo.ClearCachedData();
        game?.RequestRefresh();
    }

    private bool sessionLocked, suspended;
    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect)
            sessionLocked = true;
        else if (e.Reason is SessionSwitchReason.SessionUnlock or SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect)
            sessionLocked = false;
        game?.PauseHunger(suspended || sessionLocked);
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode is PowerModes.Resume or PowerModes.Suspend)
        {
            suspended = e.Mode == PowerModes.Suspend;
            game?.PauseHunger(suspended || sessionLocked);
        }
    }

    private void QueuePresentation(CitySnapshot snapshot)
    {
        if (!demoEnabled)
            scene?.Show(snapshot);
        if (Interlocked.Exchange(ref presentationPosted, 1) != 0)
            return;
        Dispatcher.BeginInvoke(() =>
        {
            Interlocked.Exchange(ref presentationPosted, 0);
            if (stopped || game?.Latest is not { } current)
                return;
            if (demoEnabled)
                UpdateDemoRaid(current);
            tray?.Update(current);
            panel?.Apply(current);
            workspace?.Apply(current);
        });
    }

    private (int Round, int Stage)? lastFoodWarning;

    private void AnnounceFood(CitySnapshot city)
    {
        if (city.World is not { Food: { } food } world || world.Event?.Drill == true || world.LastEvent?.Drill == true) return;
        int stage = food.Hungry ? food.Remaining.TotalMinutes <= 15 ? 5 : food.Remaining.TotalHours <= 1 ? 4 : 3
            : food.HoursLeft is <= 6 ? 2 : food.HoursLeft is <= 24 ? 1 : 0;
        if (lastFoodWarning == (food.Rounds, stage)) return;
        bool loss = lastFoodWarning is { } last && last.Round < food.Rounds;
        lastFoodWarning = (food.Rounds, stage);
        if (stage == 0 && !loss) return;
        string title = loss ? "Residents lost to hunger" :
            food.Hungry && food.Population == 1 ? "Your last resident needs food" : "Food reserve";
        Notify(title, food.Hungry
            ? $"{Math.Ceiling(food.Remaining.TotalMinutes)} min to save {food.AtRisk} of {food.Population}. Buy food in City → Services."
            : stage == 0 ? $"{food.Population} residents remain." : $"About {food.HoursLeft:0.#} hours of food left. Open City → Services.",
            NotificationAction.OpenCity, Notifier.Button("Open city", NotificationAction.OpenCity));
    }

    private void OnUpdated(CitySnapshot snapshot)
    {
        QueuePresentation(snapshot);
        Dispatcher.BeginInvoke(() =>
        {
            if (stopped)
                return;
            if (snapshot.World is { } world)
            {
                PanelPalette.SetEra(world.Era);
                workspace?.NoteEra(world.Era);
            }
            AnnounceCompletion(snapshot);
            AnnounceFood(snapshot);
            AnnounceBreakOver(snapshot);
            if (snapshot.World?.Event is { Stage: WorldEventStage.Warning, Drill: false } warning &&
                lastWorldWarning != warning.WarnedAt)
            {
                lastWorldWarning = warning.WarnedAt;
                Notify(warning.Name, $"Expected at {Text.When(warning.StartsAt)}. Open Incidents to prepare.",
                    NotificationAction.OpenCity, Notifier.Button("Open city", NotificationAction.OpenCity));
            }
        });
    }

    private void ToggleDemoRaid()
    {
        if (stopped || !demoEnabled || game?.Latest is not { } city)
            return;
        demoRaid = demoRaid is null ? DemoRaid.Start(city) : null;
        UpdateDemoRaid(city);
    }

    private void UpdateDemoRaid(CitySnapshot city)
    {
        DemoRaidFrame? frame = demoRaid?.Project(city);
        if (frame is null)
            demoRaid = null;
        scene?.Show(frame?.City ?? city, frame?.Cue);
        panel?.SetDemoRaidFrame(frame, frame is null ? DemoRaid.SuggestedDistrict(city) : null);
    }

    /// <summary>The city usually sits under other windows, so a finished session gets a notification.</summary>
    private void AnnounceCompletion(CitySnapshot snapshot)
    {
        FocusView? last = snapshot.LastFocus;
        if (!sawFirstSnapshot)
        {
            sawFirstSnapshot = true;
            lastFocusId = last?.Id;
            lastStudyAward = snapshot.LastStudyAward;
            return;
        }
        string bonus = "";
        if (snapshot.LastStudyAward is { } award && award != lastStudyAward)
        {
            lastStudyAward = award;
            bonus = award.Kind switch
            {
                StudyAwardKind.Rebuild => $"{award.Days}-day streak rebuilt · bonus {Text.Price(award.Reward)}.",
                _ => $"{award.Days}-day streak · bonus {Text.Price(award.Reward)}."
            };
        }
        if (last is { Status: FocusStatus.Completed } && last.Id != lastFocusId)
        {
            string earnings = last.RewardCoins == default ? "" : $" Earned {Text.Price(last.RewardCoins)}.";
            Notify(last.SavedEarly ? "Study session saved early" : "Study session completed",
                $"Studied for {Text.Duration(last.ElapsedMilliseconds)}.{earnings} {bonus}".TrimEnd(),
                NotificationAction.OpenStudy, Notifier.Button("Open study", NotificationAction.OpenStudy));
        }
        else if (bonus.Length > 0)
            Notify("Study streak milestone", bonus, NotificationAction.OpenStudy);
        lastFocusId = last?.Id;
    }

    private (string Session, long Phase)? announcedBreakOver;

    /// <summary>A break that waits for the player ends while they are away from the timer, so it gets a Resume button.</summary>
    private void AnnounceBreakOver(CitySnapshot snapshot)
    {
        if (snapshot.ActiveFocus is not { StudyBreak: { AwaitingResume: true } rest } focus)
            return;
        if (announcedBreakOver == (focus.Id, rest.Phase))
            return;
        announcedBreakOver = (focus.Id, rest.Phase);
        Notify("Break is over", "Study stays paused until you resume.", NotificationAction.OpenTimer,
            Notifier.Button("Resume study", NotificationAction.ResumeStudy));
    }

    private void Notify(string title, string message, NotificationAction click,
        params (string Label, NotificationAction Action)[] buttons)
    {
        if (notifier is not null)
            notifier.Show(title, message, click, buttons);
        else
            tray?.Notify(title, message);
    }

    private void OnNotificationAction(NotificationAction action)
    {
        if (stopped)
            return;
        switch (action)
        {
            case NotificationAction.OpenCity:
                ShowPanel(home: false);
                break;
            case NotificationAction.OpenStudy:
                if (game?.UsesUnified == true) ShowStudy(); else ShowPanel();
                break;
            case NotificationAction.OpenTimer:
                if (game?.UsesUnified == true) ShowStudyTimer(); else ShowPanel();
                break;
            case NotificationAction.ResumeStudy:
                if (game?.Latest?.ActiveFocus is { StudyBreak.PausesStudy: true } resting)
                    _ = RunStudyCommand(new EndStudyBreak(resting.Id), "Study resumed.");
                break;
            case NotificationAction.SaveAndEnd:
                if (game?.Latest?.ActiveFocus is { } running)
                    _ = RunStudyCommand(new SaveFocus(running.Id), null);
                break;
        }
    }

    private async void OnHotkey(StudyHotkey key)
    {
        if (stopped || game is not { } service)
            return;
        try
        {
            CitySnapshot city = await service.RefreshAsync(interaction: false);
            FocusView? focus = city.ActiveFocus;
            switch (key)
            {
                case StudyHotkey.Start when focus is null:
                    CommandResult started = await service.StartStudyAsync(null, service.FocusSettings, null, null);
                    if (started.Success)
                        Notify("Stopwatch started", $"{StudyHotkeys.Label('E')} saves the session. {StudyHotkeys.Label('B')} takes a break.",
                            NotificationAction.OpenTimer, Notifier.Button("Open timer", NotificationAction.OpenTimer));
                    else
                        Notify("Could not start a session", Text.Error(started.Code), NotificationAction.OpenTimer);
                    break;
                case StudyHotkey.Start:
                    Notify("A session is already running", $"{StudyHotkeys.Label('E')} saves it.", NotificationAction.OpenTimer,
                        Notifier.Button("Open timer", NotificationAction.OpenTimer));
                    break;
                case StudyHotkey.Break when StudyTimerDisplay.BreakCommand(focus, city) is { } command:
                    await RunStudyCommand(command, command is BeginStudyBreak ? "Break started." : "Study resumed.");
                    break;
                case StudyHotkey.Break:
                    Notify("No break available", focus is null ? "No study session is running."
                        : "Breaks come automatically in this mode, or you have no saved break time yet.", NotificationAction.OpenTimer);
                    break;
                case StudyHotkey.SaveAndEnd when focus is not null:
                    await RunStudyCommand(new SaveFocus(focus.Id), null);
                    break;
                case StudyHotkey.SaveAndEnd:
                    Notify("No study session is running", $"{StudyHotkeys.Label('S')} starts a stopwatch.", NotificationAction.OpenTimer);
                    break;
            }
        }
        catch (Exception exception) when (exception is ObjectDisposedException or InvalidOperationException)
        {
            // The app is closing.
        }
    }

    /// <param name="done">Confirmation to show, or null when the result already announces itself (a saved session).</param>
    private async Task RunStudyCommand(GameCommand command, string? done)
    {
        if (game is not { } service)
            return;
        CommandResult result = await service.ExecuteAsync(command);
        if (stopped)
            return;
        if (!result.Success)
            Notify("PitoRealm", Text.Error(result.Code), NotificationAction.OpenTimer);
        else if (done is not null)
            Notify("Study timer", done, NotificationAction.OpenTimer, Notifier.Button("Open timer", NotificationAction.OpenTimer));
    }

    private void ShowPanel() => ShowPanel(home: true);

    private void ShowPanel(bool home)
    {
        if (stopped)
            return;
        if (GetWorkspace() is { } window)
        {
            // The workspace opens on Home, which links to whatever in the city needs attention.
            if (home)
                window.ShowHome();
            else
                window.ShowCity();
            return;
        }
        if (panel is null)
            return;
        panel.Place(placement);
        panel.Show();
        panel.Place(placement);
        if (panel.WindowState == WindowState.Minimized)
            panel.WindowState = WindowState.Normal;
        panel.Activate();
    }

    private WorkspaceWindow? GetWorkspace() => workspace ??= createWorkspace?.Invoke();

    private void TogglePanel()
    {
        if ((workspace?.IsCityOpen == true || workspace?.IsHomeOpen == true) && workspace.IsActive)
            workspace.Hide();
        else if (panel?.IsVisible == true)
            panel.Hide();
        else
            ShowPanel();
    }

    private void ShowStudy() => OpenStudy();

    private void ShowStudyTimer() => OpenStudy(timer: true);

    private void OpenStudy(bool timer = false)
    {
        if (stopped || GetWorkspace() is not { } window)
            return;
        window.SetPresentationAvailable(desktopSession?.CanPresent != false);
        window.ShowStudy(timer);
    }

    private void ShowMiniTimer()
    {
        if (!stopped && game is { } service)
        {
            if (workspace?.IsStudyOpen == false)
                workspace.Hide();
            StudyTimerWindow.ShowFor(service, placement, desktopSession?.CanPresent != false, ShowStudyTimer, ShowStudySettings);
        }
    }

    private void ShowSettings()
    {
        if (!stopped)
            GetWorkspace()?.ShowSettings(placement);
    }

    private void ShowStudySettings()
    {
        if (!stopped)
            GetWorkspace()?.ShowSettings(placement, study: true);
    }

    private void PlaceSurfaces()
    {
        if (stopped)
            return;
        panel?.Place(placement);
        workspace?.RefreshDisplays(placement);
        if (game is { } service)
            StudyTimerWindow.UpdateDisplay(service, placement);
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        if (stopped)
            return;
        scene?.SetPlacement(placement);
        panel?.Place(placement);
        workspace?.RefreshDisplays(placement);
        if (game is { } service)
            StudyTimerWindow.UpdateDisplay(service, placement);
    });

    private void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.WorkArea))
            Dispatcher.BeginInvoke(() =>
            {
                if (stopped)
                    return;
                scene?.SetPlacement(placement);
                PlaceSurfaces();
            });
        else if (e.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
            Dispatcher.BeginInvoke(() =>
            {
                if (!stopped)
                    scene?.SetPlacement(placement);
            });
    }

    private void RequestExit()
    {
        if (game?.Latest?.ActiveFocus is not null)
        {
            MessageBoxResult answer = MessageBox.Show(
                "A study session is running. Quitting interrupts the session without awarding coins.\n\nQuit anyway?",
                "PitoRealm", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes)
                return;
        }
        Stop();
        Shutdown(0);
    }

    private async void SwitchMode(CityProfile destination)
    {
        if (stopped || game is not { } current)
            return;
        try
        {
            if ((await current.RefreshAsync(interaction: false)).ActiveFocus is not null)
            {
                Notify("PitoRealm", "Finish or cancel the study session before switching cities.", NotificationAction.OpenTimer);
                return;
            }
            if (stopped)
                return;

            string executable = Environment.ProcessPath
                ?? throw new InvalidOperationException("Could not find the PitoRealm executable.");
            var start = new ProcessStartInfo(executable) { UseShellExecute = false };
            if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
                start.ArgumentList.Add(typeof(App).Assembly.Location);
            if (destination == CityProfile.SmallDemo)
                start.ArgumentList.Add("--demo");
            else if (destination == CityProfile.LargeDemo)
                start.ArgumentList.Add("--demo-large");
            else if (destination == CityProfile.Test)
                start.ArgumentList.Add("--test");

            Stop();
            using Process? next = Process.Start(start);
            Shutdown(0);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or Win32Exception)
        {
            MessageBox.Show($"Could not switch PitoRealm profiles: {exception.Message}", "PitoRealm",
                MessageBoxButton.OK, MessageBoxImage.Error);
            if (stopped)
                Shutdown(1);
        }
    }

    private void Fail(Exception exception)
    {
        if (stopped)
            return;
        MessageBox.Show($"PitoRealm could not read or write the save and will close:\n{exception.Message}", "PitoRealm",
            MessageBoxButton.OK, MessageBoxImage.Error);
        Stop();
        Shutdown(1);
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        Stop();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Stop();
        base.OnExit(e);
    }

    private void Stop()
    {
        if (stopped)
            return;
        stopped = true;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        SystemEvents.TimeChanged -= OnSystemTimeChanged;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
        if (game is not null)
        {
            game.Updated -= OnUpdated;
            game.ClockUpdated -= QueuePresentation;
        }
        desktopSession?.Dispose();
        daily?.Dispose();
        notifier?.Dispose();
        tray?.Dispose();
        workspace?.CloseWorkspace();
        scene?.Dispose();
        if (game is not null)
            StudyTimerWindow.CloseFor(game);
        if (panel is not null)
        {
            panel.AllowClose = true;
            panel.Close();
        }
        game?.Dispose();
        showWait?.Unregister(null);
        showRequest?.Dispose();
        instance?.ReleaseMutex();
        instance?.Dispose();
        desktopInstance?.ReleaseMutex();
        desktopInstance?.Dispose();
    }
}

internal sealed record LaunchOptions(EngineOptions Engine, bool Background, string? PreviewPath,
    CityProfile Profile, bool CanSwitchMode, bool OpenMiniTimer)
{
    public const string Usage =
        "PitoRealm.Desktop [--demo | --demo-large | --test | --db path] [--seed value] [--background] [--mini-timer] [--preview image.png]";

    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        EngineOptions engine = EngineOptions.ForLocalUser();
        bool background = false;
        bool openMiniTimer = false;
        CityProfile profile = CityProfile.Live;
        bool customDatabase = false;
        string? preview = null;
        for (int index = 0; index < args.Count; index++)
        {
            string Value() => index + 1 < args.Count
                ? args[++index]
                : throw new ArgumentException($"Missing value for {args[index]}.");
            switch (args[index])
            {
                case "--db":
                    engine = engine with { DatabasePath = Value() };
                    customDatabase = true;
                    break;
                case "--demo":
                case "--demo-large":
                case "--test":
                    CityProfile requested = args[index] switch
                    {
                        "--demo" => CityProfile.SmallDemo,
                        "--demo-large" => CityProfile.LargeDemo,
                        _ => CityProfile.Test
                    };
                    if (profile != CityProfile.Live && requested != profile)
                        throw new ArgumentException("Choose only one PitoRealm profile.");
                    profile = requested;
                    break;
                case "--seed":
                    engine = engine with { Seed = Value() };
                    break;
                case "--background":
                    background = true;
                    break;
                case "--mini-timer":
                    openMiniTimer = true;
                    break;
                case "--preview":
                    preview = Value();
                    break;
                case Notifier.ActivationArgument:
                    // Windows relaunches a closed app this way when one of its notifications is clicked.
                    background = true;
                    break;
                default:
                    throw new ArgumentException($"Unknown argument {args[index]}.");
            }
        }
        if (profile != CityProfile.Live)
        {
            if (customDatabase || preview is not null || engine.Seed is not null)
                throw new ArgumentException("Demo profiles use separate saves and accept the --background and --mini-timer options.");
            engine = DemoSave.Options(profile);
        }
        return new(engine, background, preview, profile, !customDatabase, openMiniTimer);
    }
}
