using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;
using PitoRealm.Desktop.Wallpaper;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class WorkspaceWindow : Window
{
    private readonly GameService game;
    private readonly WorldPanel cityPanel;
    private readonly HomePanel homePanel;
    private readonly StudyBoard studyBoard;
    private readonly DisplaySettingsPanel settingsPanel;
    private readonly Action<bool, StreetSelection?> publish;
    private readonly Action openMini;
    private StreetSelection? streetSelection;
    private bool closingForShutdown;

    public WorkspaceWindow(GameService game, string title, bool allowDrills, Action<bool, StreetSelection?> publish,
        Action<StripPlacement> updatePlacement, Action openMini, Action openStudySettings, Daily.DailyTools? daily = null)
    {
        this.game = game;
        this.publish = publish;
        this.openMini = openMini;
        InitializeComponent();
        Title = title;
        Icon = TrayIcon.WindowIcon();
        cityPanel = new WorldPanel(game, title, allowDrills);
        studyBoard = new StudyBoard(game, this, openMini, openStudySettings);
        settingsPanel = new DisplaySettingsPanel(game, updatePlacement, CloseSettings, daily);
        homePanel = new HomePanel(game, OpenCityPage, () => ShowStudy(timer: true));
        HomePage.Content = homePanel;
        CityPage.Content = cityPanel;
        StudyPage.Content = studyBoard;
        SettingsContent.Content = settingsPanel;
        WorkspaceTabs.SelectionChanged += OnPageChanged;
        SourceInitialized += (_, _) => Native.PreferSquareCorners(new WindowInteropHelper(this).Handle);
        IsVisibleChanged += (_, _) => PublishStreetState();
        StateChanged += (_, _) =>
        {
            studyBoard.SetWindowMinimized(WindowState == WindowState.Minimized);
            if (IsCityOpen)
                ApplyLatestCity();
            PublishStreetState();
        };
        Closing += (_, args) =>
        {
            if (!closingForShutdown)
            {
                args.Cancel = true;
                Hide();
            }
        };
        KeyDown += OnKeyDown;
        cityPanel.StreetSelectionChanged += value =>
        {
            streetSelection = value;
            PublishStreetState();
        };
    }

    private bool SettingsOpen => SettingsContent.Visibility == Visibility.Visible;
    private bool IsOpen => IsVisible && WindowState != WindowState.Minimized;
    public bool IsCityOpen => IsOpen && CityPage.IsSelected && !SettingsOpen;
    public bool IsHomeOpen => IsOpen && HomePage.IsSelected && !SettingsOpen;

    public void ShowHome()
    {
        ShowPage(HomePage);
        homePanel.Render(game.Latest);
    }

    private void OpenCityPage(HomePanel.CityPage page)
    {
        ShowCity();
        cityPanel.OpenPage(page);
    }
    public bool IsStudyOpen => IsOpen && StudyPage.IsSelected && !SettingsOpen;

    public void ShowCity(int? plot = null, bool wallet = false)
    {
        ShowPage(CityPage);
        ApplyLatestCity();
        if (plot is { } index)
            cityPanel.SelectPlot(index);
        else if (wallet)
            cityPanel.OpenWallet();
    }

    public void ShowStudy(bool timer = false)
    {
        ShowPage(StudyPage);
        if (timer)
            studyBoard.OpenStudyTimer();
    }

    public void ShowSettings(StripPlacement placement, bool study = false)
    {
        WorkspaceTabs.Visibility = Visibility.Collapsed;
        SettingsContent.Visibility = Visibility.Visible;
        if (study)
            WorkspaceTabs.SelectedItem = StudyPage;
        settingsPanel.Refresh(placement);
        settingsPanel.Open(study, StudyPage.IsSelected);
        PublishStreetState();
        Reveal();
    }

    public void RefreshDisplays(StripPlacement placement)
    {
        if (SettingsOpen)
            settingsPanel.Refresh(placement);
    }

    public void SetPresentationAvailable(bool available) => studyBoard.SetPresentationAvailable(available);

    private Era? seenEra;
    private Grid? eraBanner;

    /// <summary>Celebrates an era the city just reached, if the workspace is on screen to show it.</summary>
    public void NoteEra(Era era)
    {
        Era? previous = seenEra;
        seenEra = era;
        if (previous is not { } from || era <= from || !IsOpen || eraBanner is not null)
            return;
        EraRule before = WorldRules.For(from), after = WorldRules.For(era);
        var unlocks = new List<string>
        {
            Text.Quantity(WorldRules.Catalog.Count(item => item.Era == era), "new building"),
            $"+{after.PlotLimit - before.PlotLimit} lots",
            "a new accent colour"
        };
        eraBanner = Celebration.EraBanner(from, era, unlocks, () =>
        {
            ((Grid)Content).Children.Remove(eraBanner);
            eraBanner = null;
            ShowCity();
        });
        ((Grid)Content).Children.Add(eraBanner);
    }

    public void Apply(CitySnapshot city)
    {
        if (IsCityOpen)
            cityPanel.Apply(city);
    }

    public void CloseWorkspace()
    {
        closingForShutdown = true;
        studyBoard.CloseBoard();
        Close();
    }

    private void ShowPage(TabItem page)
    {
        WorkspaceTabs.SelectedItem = page;
        CloseSettings();
        Reveal();
    }

    private void CloseSettings()
    {
        if (!SettingsOpen)
            return;
        SettingsContent.Visibility = Visibility.Collapsed;
        WorkspaceTabs.Visibility = Visibility.Visible;
        if (IsCityOpen)
            ApplyLatestCity();
        PublishStreetState();
        ((TabItem)WorkspaceTabs.SelectedItem).Focus();
    }

    private void Reveal()
    {
        if (!IsVisible)
            Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    private void OnPageChanged(object sender, SelectionChangedEventArgs args)
    {
        if (args.OriginalSource != WorkspaceTabs)
            return;
        if (IsCityOpen)
            ApplyLatestCity();
        PublishStreetState();
    }

    private void ApplyLatestCity()
    {
        if (game.Latest is { } city)
            cityPanel.Apply(city);
    }

    private void OnKeyDown(object sender, KeyEventArgs args)
    {
        if (IsStudyOpen && args.Key == Key.M && Keyboard.Modifiers == ModifierKeys.Control)
        {
            args.Handled = true;
            openMini();
        }
        else if (args.Key == Key.Escape)
        {
            args.Handled = true;
            if (SettingsOpen)
                CloseSettings();
            else if (!IsCityOpen || !cityPanel.CancelPlotAction())
                Hide();
        }
    }

    private void PublishStreetState() => publish(IsCityOpen, IsCityOpen ? streetSelection : null);
}
