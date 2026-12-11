using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;
using PitoRealm.Desktop.Wallpaper;

namespace PitoRealm.Desktop.Panel;

/// <summary>
/// The control panel. Its close button only hides it: the timer and the city keep running.
/// </summary>
internal partial class ControlPanel : Window
{
    private const int HistoryPage = 50;
    private readonly GameService game;
    private readonly Action? toggleDemoRaid;
    private readonly PanelModel model = new();
    private readonly CityPainter painter = new();
    private readonly WriteableBitmap miniature = new(CityPainter.NeighborhoodWidth, CityPainter.Height, 96, 96,
        PixelFormats.Bgra32, null);
    private (DistrictView District, bool HasAlert, bool HasHighlight, DemoRaidCue? Raid)? lastPreview;
    private DemoRaidFrame? demoRaidFrame;
    private long historyVersion = -1;
    private bool loadingHistory;
    private bool busy;

    public ControlPanel(GameService game, string? demoName, Action? toggleDemoRaid)
    {
        this.game = game;
        this.toggleDemoRaid = toggleDemoRaid;
        InitializeComponent();
        Exchange.ExchangeRequested += command => Run(command, "Coins exchanged.");
        if (demoName is not null)
        {
            Title = $"PitoRealm · {demoName}";
            AppHeading.Text = Title;
        }
        if (toggleDemoRaid is not null)
            DemoRaidCard.Visibility = Visibility.Visible;
        DataContext = model;
        Icon = TrayIcon.WindowIcon();
        Neighborhood.Source = miniature;
        IsVisibleChanged += async (_, _) =>
        {
            if (IsVisible)
                await OnShownAsync();
        };
    }

    /// <summary>Set by the app just before it exits, so closing really closes.</summary>
    public bool AllowClose { get; set; }

    public void Place(StripPlacement placement) => SidebarPlacement.Apply(this, placement);

    public void SetSceneStatus(string status)
    {
        model.SceneStatus = status;
    }

    public void SetDemoRaidFrame(DemoRaidFrame? frame, int? suggestedDistrict)
    {
        bool changingPreview = frame?.Cue != demoRaidFrame?.Cue;
        demoRaidFrame = frame;
        DemoRaidButton.IsEnabled = frame is not null || suggestedDistrict.HasValue;
        DemoRaidButton.Content = frame is null ? "Simulate robot raid" : "End simulation";
        DemoRaidMessage.Text = frame?.Message ?? (suggestedDistrict is { } id
            ? $"Drill in district {id}."
            : "Choose a district with a functioning outpost or barracks.");
        SelectedDistrictLabel.Visibility = frame is null ? Visibility.Visible : Visibility.Collapsed;
        DemoDistrictLabel.Visibility = frame is null ? Visibility.Collapsed : Visibility.Visible;
        if (frame is not null)
            DemoDistrictLabel.Text = $"K{frame.Cue.DistrictId} · simulation";
        if (changingPreview && IsVisible && model.Snapshot is { } city)
            DrawNeighborhood(city);
    }

    public void Apply(CitySnapshot snapshot)
    {
        // Hidden panels skip the work; showing the panel refreshes everything.
        if (!IsVisible)
            return;
        model.Apply(snapshot);
        Exchange.ApplyWallet(snapshot.Wallet);
        DrawNeighborhood(snapshot);
        if (snapshot.HistoryVersion != historyVersion && HistoryTab.IsSelected)
            _ = LoadHistoryAsync(more: false);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowClose)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
            e.Handled = true;
            return;
        }
        base.OnPreviewKeyDown(e);
    }

    private void OnHide(object sender, RoutedEventArgs e) => Hide();

    private void OnDemoRaid(object sender, RoutedEventArgs e) => toggleDemoRaid?.Invoke();

    private void OnDistrictChanged(object sender, SelectionChangedEventArgs e)
    {
        if (model.Snapshot is { } snapshot)
            Dispatcher.BeginInvoke(() => DrawNeighborhood(model.Snapshot ?? snapshot));
    }

    private void DrawNeighborhood(CitySnapshot snapshot)
    {
        int districtId = demoRaidFrame?.Cue.DistrictId ?? model.SelectedDistrict.Id;
        snapshot = demoRaidFrame?.City ?? snapshot;
        DistrictView district = snapshot.Districts[districtId - 1];
        DemoRaidCue? raid = demoRaidFrame?.Cue;
        bool hasAlert = raid is not null || snapshot.PendingIncident?.DistrictId == district.Id;
        bool hasHighlight = district.Buildings.Any(building => building.HighlightUntil > snapshot.Now);
        if (lastPreview is { } previous && previous.HasAlert == hasAlert && previous.HasHighlight == hasHighlight &&
            previous.Raid == raid &&
            previous.District.Id == district.Id && previous.District.Status == district.Status &&
            previous.District.Lots == district.Lots && previous.District.HasPower == district.HasPower &&
            previous.District.HasWater == district.HasWater && previous.District.LowReserve == district.LowReserve &&
            previous.District.Buildings.SequenceEqual(district.Buildings))
            return;

        lastPreview = (district, hasAlert, hasHighlight, raid);
        uint[] pixels = painter.PaintNeighborhood(snapshot, district, raid);
        miniature.WritePixels(new Int32Rect(0, 0, miniature.PixelWidth, miniature.PixelHeight), pixels,
            miniature.PixelWidth * sizeof(uint), 0);
    }

    private async Task OnShownAsync()
    {
        try
        {
            // Opening the panel counts as an interaction: a due warning may be published now.
            Apply(await game.RefreshAsync(interaction: true));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            model.StatusMessage = $"Could not load the city: {exception.Message}";
        }
    }

    private async Task Run(GameCommand command, string? success = null, Action? afterSuccess = null)
    {
        if (busy)
            return;
        busy = true;
        try
        {
            CommandResult result = await game.ExecuteAsync(command);
            model.StatusMessage = result.Success ? success ?? "Xong." : Text.Error(result.Code);
            if (game.Latest is { } latest)
                Apply(latest);
            if (result.Success)
                afterSuccess?.Invoke();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            model.StatusMessage = $"Error: {exception.Message}";
        }
        finally
        {
            busy = false;
        }
    }

    private bool Confirm(string message) =>
        MessageBox.Show(this, message, "PitoRealm", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    private async void OnStartFocus(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string tag } && int.TryParse(tag, out int minutes))
            await Run(new StartFocus(minutes), "Study session started. You can hide the panel while the timer runs.");
    }

    private async void OnCancelFocus(object sender, RoutedEventArgs e)
    {
        if (model.SessionId is { } session &&
            Confirm("Cancel this session? An incomplete session earns no coins."))
            await Run(new CancelFocus(session), "Session stopped.");
    }

    private async void OnAutoTopUp(object sender, RoutedEventArgs e)
    {
        bool enabled = sender is CheckBox { IsChecked: true };
        await Run(new SetAutoTopUp(enabled), enabled ? "Auto-refill enabled." : "Auto-refill disabled.");
    }

    private async void OnOpenDistrict(object sender, RoutedEventArgs e)
    {
        DistrictRow district = model.SelectedDistrict;
        if (Confirm($"{district.OpenText}?"))
            await Run(new OpenDistrict(district.Id), $"Opened district {district.Id}.");
    }

    private async void OnBuyPack(object sender, RoutedEventArgs e) =>
        await Run(new BuyUtilityPack(model.SelectedDistrict.Id), "Added 72 hours of utility service.");

    private async void OnResume(object sender, RoutedEventArgs e) =>
        await Run(new ResumeDistrict(model.SelectedDistrict.Id), "The district is recovering using its saved reserve.");

    private async void OnBuySupply(object sender, RoutedEventArgs e) =>
        await Run(new BuySupplies(model.SelectedDistrict.Id), "Bought one supply crate.");

    private async void OnRepair(object sender, RoutedEventArgs e)
    {
        if (model.SelectedDistrict.SelectedBuilding is { } building)
            await Run(new RepairBuilding(building.Id), $"Repaired {building.Name}.");
    }

    private async void OnMove(object sender, RoutedEventArgs e)
    {
        DistrictRow district = model.SelectedDistrict;
        if (district.SelectedBuilding is not { } building)
            return;
        if (district.SelectedMoveLot is not { } lot)
        {
            model.StatusMessage = "Choose a destination lot first.";
            return;
        }
        await Run(new MoveBuilding(building.Id, lot), $"Moved {building.Name} to lot {lot}.");
    }

    private async void OnDemolish(object sender, RoutedEventArgs e)
    {
        if (model.SelectedDistrict.SelectedBuilding is { } building &&
            Confirm($"Demolish {building.Name}? Coins will not be refunded."))
            await Run(new DemolishBuilding(building.Id), $"Demolished {building.Name}.");
    }

    private async void OnBuy(object sender, RoutedEventArgs e)
    {
        if (!model.CanBuy || model.SelectedItem is not { } item || model.BuildDistrict is not { } district)
            return;
        int? lot = item.Item.Lots > 0 ? model.BuildLot?.Index : null;
        string success = lot is { } placed
            ? $"Built {item.Name} in district {district.Id}, lot {placed}."
            : $"Bought {item.Name} for district {district.Id}.";
        await Run(new PurchaseBuilding(item.Item.Id, district.Id, lot), success, () =>
        {
            model.SelectedDistrict = district;
            model.SelectBuildLot();
            if (model.Snapshot is { } snapshot)
                DrawNeighborhood(snapshot);
        });
    }

    private async void OnPlace(object sender, RoutedEventArgs e)
    {
        if (model.CanPlace && model.SelectedBlueprint is { } blueprint && model.BuildDistrict is { } district &&
            model.BuildLot is { } lot)
            await Run(new PlaceBlueprint(blueprint.Id, district.Id, lot.Index), $"Rebuilt {blueprint.Name}.");
    }

    private async void OnTabChanged(object sender, SelectionChangedEventArgs e)
    {
        // SelectionChanged bubbles up from the lists inside the tabs; only react to the tabs themselves.
        if (ReferenceEquals(e.OriginalSource, Tabs) && HistoryTab.IsSelected)
            await LoadHistoryAsync(more: false);
    }

    private async void OnMoreHistory(object sender, RoutedEventArgs e) => await LoadHistoryAsync(more: true);

    private async Task LoadHistoryAsync(bool more)
    {
        long version = model.Snapshot?.HistoryVersion ?? -1;
        if (loadingHistory || (more ? !model.HasMoreHistory : historyVersion == version))
            return;
        loadingHistory = true;
        try
        {
            long? before = more && model.History.Count > 0 ? model.History[^1].Sequence : null;
            IReadOnlyList<HistoryEntry> page = await game.HistoryAsync(before, HistoryPage);
            if (!more)
            {
                model.History.Clear();
                historyVersion = version;
            }
            foreach (HistoryEntry entry in page)
            {
                model.History.Add(new HistoryRow(entry.Sequence, Text.When(entry.At), Text.Event(entry.EventType),
                    Text.Detail(entry), Text.Delta(entry.Delta)));
            }
            model.HasMoreHistory = page.Count == HistoryPage;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            model.StatusMessage = $"Could not read the city log: {exception.Message}";
        }
        finally
        {
            loadingHistory = false;
        }
    }
}
