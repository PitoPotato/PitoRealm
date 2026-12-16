using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;
using Condition = PitoRealm.Core.Condition;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class WorldPanel : UserControl
{
    private readonly GameService game;
    private readonly bool allowDrills;
    private CitySnapshot? snapshot;
    private long historyVersion = -1;
    private bool busy;
    private bool loadingHistory;
    private Era? residentCatalogueEra;

    public WorldPanel(GameService game, string title, bool allowDrills)
    {
        this.game = game;
        this.allowDrills = allowDrills;
        InitializeComponent();
        TitleText.Text = title == "PitoRealm" ? "City management" : title;
        DrillCard.Visibility = allowDrills && !game.HasTestControls ? Visibility.Visible : Visibility.Collapsed;
        TestCard.Visibility = game.HasTestControls ? Visibility.Visible : Visibility.Collapsed;
        Exchange.UseDockLayout();
        Exchange.ExchangeRequested += command => Run(command, "Coins exchanged.");
        SizeChanged += (_, args) =>
        {
            double width = args.NewSize.Width;
            bool stacked = width < 475;
            WalletShortcut.Visibility = width < 610 ? Visibility.Collapsed : Visibility.Visible;
            PopulationShortcut.Visibility = width < 810 ? Visibility.Collapsed : Visibility.Visible;
            WorldTabs.Tag = width < 600;
            ServiceGrid.Columns = width < 570 ? 1 : 2;
            Requirements.Columns = width < 570 ? 2 : 4;
            bool compact = width < 630 || args.NewSize.Height < 490;
            CityScroll.VerticalScrollBarVisibility = compact ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
            EraPicker.Visibility = compact ? Visibility.Visible : Visibility.Collapsed;
            EraFilters.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
            InspectorColumn.Width = new GridLength(stacked ? 0 : Math.Clamp(width * 0.29, 174, 254));
            Grid.SetColumn(InspectorPane, stacked ? 0 : 1);
            Grid.SetRow(StreetScroll, stacked ? 1 : 0);
            CompactCatalogueRow.Height = stacked ? GridLength.Auto : new GridLength(0);
            InspectorPane.Margin = stacked ? new Thickness(0, 0, 0, 10) : new Thickness(0);
            PropertyButtons.Columns = stacked || InspectorColumn.Width.Value >= 219 ? 2 : 1;
            ResizeStreet(stacked ? 4 : width < 620 ? 6 : 7);
        };
        StreetScroll.SizeChanged += (_, args) =>
        {
            int width = (int)args.NewSize.Width - 12;
            BuildingCards.Columns = PlanCards.Columns = Math.Clamp(width / 125, 1, 5);
            ManagementCards.Columns = width < 310 ? 1 : 2;
        };
    }

    internal event Action<StreetSelection?>? StreetSelectionChanged;

    private bool IsDrill => snapshot?.World?.Event?.Drill == true || snapshot?.World?.LastEvent?.Drill == true;

    public void Apply(CitySnapshot city)
    {
        if (city.World is not { } world)
            return;
        CitySnapshot? previous = snapshot;
        WorldView? previousWorld = previous?.World;
        bool wasDrill = IsDrill;
        snapshot = city;
        DistrictView district = city.Districts[0];
        EraRule era = WorldRules.For(world.Era);
        bool eraChanged = previousWorld?.Era != world.Era;
        EraTitle.Text = era.Name;
        PopulationSummary.Text = $"{world.Population:N0} / {world.ResidentCapacity:N0}";
        AutomationProperties.SetName(PopulationShortcut, $"Open residents. {world.Population:N0} of {world.ResidentCapacity:N0} resident slots used");
        if (previous is null || previous.Wallet != city.Wallet)
        {
            WalletSummary.Children.Clear();
            WalletSummary.Children.Add(CoinRow(city.Wallet, includeZero: true));
            if (previous is not null && IsVisible)
                Motion.Bump(WalletSummary);
            AutomationProperties.SetName(WalletShortcut,
                $"Open wallet. {city.Wallet.Copper:N0} copper, {city.Wallet.Silver:N0} silver, {city.Wallet.Gold:N0} gold");
        }
        ExchangeRates.Text = $"1 gold = {Rules.CoinExchangeRate(Currency.Gold, Currency.Silver)} silver · " +
            $"1 silver = {Rules.CoinExchangeRate(Currency.Silver, Currency.Copper)} copper";
        CopperTotal.Text = city.Wallet.Copper.ToString("N0");
        SilverTotal.Text = city.Wallet.Silver.ToString("N0");
        GoldTotal.Text = city.Wallet.Gold.ToString("N0");
        Exchange.ApplyWallet(city.Wallet);

        UpdateServices(city, world, district, previous);
        UpdateFood(city, world);
        UpdateGarage(city, world, previous);
        UpdateResidents(city, world, previousWorld);
        if (eraChanged)
            UpdateEraOptions(world);
        UpdateEra(city, world, era, eraChanged || previousWorld is null || !previousWorld.Requirements.SequenceEqual(world.Requirements));
        UpdateIncident(city, world, previousWorld);
        if (eraChanged || previous is null || previousWorld?.OwnedPlots != world.OwnedPlots ||
            city.Wallet != previous.Wallet || wasDrill != IsDrill || previous.Districts[0].HasPower != district.HasPower ||
            !previous.Districts[0].Buildings.SequenceEqual(district.Buildings) || !previous.Blueprints.SequenceEqual(city.Blueprints))
        {
            if (eraChanged)
                catalogueEra = world.Era;
            if (selectedPlot is null || selectedPlot >= MapPlotCount(world))
                RevealPlot(FirstPlot(city, world));
            UpdatePlots();
        }
        PublishStreetSelection();
    }

    private void UpdateServices(CitySnapshot city, WorldView world, DistrictView district, CitySnapshot? previous)
    {
        PowerGridView? grid = world.PowerGrid;
        FuelReserveView? fuelReserve = world.FuelReserve;
        FuelRule? fuel = WorldRules.FuelFor(world.Era);
        string service = fuel?.Name ?? "Electricity";
        string unit = fuel?.Unit ?? "EU";
        int pack = WorldRules.UtilityPackUnits(world.Era);
        int capacity = pack * WorldRules.UtilityStoragePacks;
        decimal stored = grid?.StoredUnits ?? fuelReserve?.StoredUnits ?? 0;
        int demand = grid?.DemandPerHour ?? fuelReserve?.DemandPerHour ?? 0;
        int available = grid?.AvailableGenerationPerHour ?? fuelReserve?.AvailableProductionPerHour ?? 0;
        int local = grid?.LocalSupplyPerHour ?? fuelReserve?.LocalSupplyPerHour ?? 0;
        int draw = demand - local;
        UtilityLine.Text = district.HasPower ? service : $"{service} interrupted";
        ReserveLabel.Text = $"Stored · {stored:N1} / {capacity:N0} {unit}";
        RuntimeLabel.Text = !district.HasPower ? "Reserve depleted" : draw > 0
            ? $"Time remaining · {Duration(TimeSpan.FromMilliseconds(district.ReserveMilliseconds))}"
            : demand > 0 ? "Fully supplied by local production" : "No demand";
        SetMeter(ReserveMeter, (double)stored, capacity, district.LowReserve || !district.HasPower);
        UtilityDetails.Text = $"Demand · {demand:N0} {unit}/h\n" +
            $"Local supply · {local:N0} / {available:N0} {unit}/h available\n" +
            $"Reserve draw · {draw:N0} {unit}/h";
        SetMeter(DemandMeter, local, demand);
        GenerationLimit.Text = fuel is not null ? "One fuel site per city. Upgrade it as you advance." :
            $"Local plants can cover the first {WorldRules.LocalBaseLoadPerHour} EU/h and up to " +
            $"{WorldRules.LocalAdditionalLoadPercent}% of additional demand.";
        PowerPurchaseLabel.Text = $"Buy {pack:N0} {unit} · {Text.Price(WorldRules.UtilityPackPrice)}";
        AutoTopUpLabel.Text = "Buy one pack after studying when 24 hours or less remain";
        UnrestNotice.Text = world.UnrestAt is { } unrest && world.Event is null ? $"Unrest may begin at {Text.When(unrest)}." : "";
        UnrestNotice.Visibility = UnrestNotice.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (previous?.World is not { } oldWorld || previous.Districts[0].PolicePoints != district.PolicePoints ||
            previous.Districts[0].ArmyPoints != district.ArmyPoints || oldWorld.DamagedVehicles != world.DamagedVehicles ||
            oldWorld.CivilianLosses != world.CivilianLosses)
        {
            DefenseMetrics.Children.Clear();
            DefenseMetrics.Children.Add(MetricChip("\uEA18", $"{district.PolicePoints} police"));
            DefenseMetrics.Children.Add(MetricChip("\uEA18", $"{district.ArmyPoints} military"));
            DefenseMetrics.Children.Add(MetricChip("\uE804", Text.Quantity(world.DamagedVehicles, "damaged public vehicle")));
            DefenseMetrics.Children.Add(MetricChip("\uE716", $"Civilian losses · {world.CivilianLosses}"));
        }
        SupplyLabel.Text = $"Supply crates · {district.Supplies} / {WorldRules.MaximumSupplies}";
        SetMeter(SupplyMeter, district.Supplies, WorldRules.MaximumSupplies);
        PowerButton.IsEnabled = !IsDrill && (world.ResidentCapacity > 0 || world.Population > 0) &&
            stored <= capacity - pack && city.Wallet.Covers(WorldRules.UtilityPackPrice);
        DefenseKit kit = WorldRules.Kit(world.Era);
        SupplyButton.Content = $"{kit.Name} · {Text.Price(kit.Price)}";
        SupplyButton.IsEnabled = !IsDrill && district.Supplies < WorldRules.MaximumSupplies && city.Wallet.Covers(kit.Price);
        VehicleButton.IsEnabled = !IsDrill && world.DamagedVehicles > 0 && city.Wallet.Copper > 0;
        AutoTopUp.IsChecked = city.AutoTopUp;
    }

    private void UpdateResidents(CitySnapshot city, WorldView world, WorldView? previous)
    {
        if (residentCatalogueEra != world.Era)
        {
            residentCatalogueEra = world.Era;
            ResidentType.Items.Clear();
            foreach (ResidentKind item in WorldRules.ResidentKinds.Where(item => item.Era <= world.Era).OrderByDescending(item => item.Era))
            {
                string caption = $"{item.Name} · {WorldRules.For(item.Era).Name}";
                var option = new ComboBoxItem { Tag = item, Content = ResidentBadge(item, caption) };
                AutomationProperties.SetName(option, caption);
                ResidentType.Items.Add(option);
            }
            ResidentType.SelectedIndex = 0;
        }
        PopulateResidentPurchase(city, world);
        if (previous is null || previous.ResidentCounts.Count != world.ResidentCounts.Count ||
            world.ResidentCounts.Any(pair => previous.ResidentCounts.GetValueOrDefault(pair.Key) != pair.Value))
        {
            ResidentRoster.Children.Clear();
            foreach (ResidentKind kind in WorldRules.ResidentKinds.Where(kind => world.ResidentCounts.ContainsKey(kind.Id)))
            {
                var badge = ResidentBadge(kind, $"{world.ResidentCounts[kind.Id]} × {kind.Name}");
                badge.Margin = new Thickness(0, 0, 9, 4);
                ResidentRoster.Children.Add(badge);
            }
        }
    }

    private void OnResidentTypeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (snapshot is { World: { } world } city)
            PopulateResidentPurchase(city, world);
    }

    private void PopulateResidentPurchase(CitySnapshot city, WorldView world)
    {
        if (ResidentType.SelectedItem is not ComboBoxItem { Tag: ResidentKind kind })
            return;
        int fed = world.Food.RecruitLimit(kind.Era);
        int max = (int)Math.Min(Math.Min(fed, world.FreeResidentSlots), city.Wallet.Copper / kind.CopperCost);
        PopulationCount.Text = $"{world.Population} / {world.ResidentCapacity}";
        PopulationCapacity.Text = world.Population > world.ResidentCapacity
            ? $"{Text.Quantity(world.Population - world.ResidentCapacity, "resident")} over capacity"
            : $"{Text.Quantity(world.FreeResidentSlots, "slot")} available";
        SetMeter(PopulationMeter, world.Population, world.ResidentCapacity, world.Population > world.ResidentCapacity);
        RecruitPrice.Text = $"{Text.Price(new(kind.CopperCost))} per resident · {FoodRules.For(kind.Era).Rations:0.0} food/h\n" +
            $"After one more · {world.Food.Demand + FoodRules.For(kind.Era).Rations:0.0}/h total · " +
            Forecast(world.Food.Stored + world.Food.Gift, world.Food.Demand + FoodRules.For(kind.Era).Rations - world.Food.Potential);
        RecruitOne.Content = RecruitLabel(1, kind);
        RecruitFive.Content = RecruitLabel(5, kind);
        RecruitOne.IsEnabled = !IsDrill && max >= 1;
        RecruitFive.IsEnabled = !IsDrill && max >= 5;
        RecruitMax.Tag = max;
        RecruitMax.Content = max > 0 ? $"Recruit max ({max}) · {Text.Price(new(max * kind.CopperCost))}" : "Recruit max";
        RecruitMax.IsEnabled = !IsDrill && max > 0;
        RecruitHint.Text = IsDrill ? "End the drill to recruit residents."
            : world.FreeResidentSlots == 0 ? "Build or repair a building to make room for new residents."
            : fed == 0 ? "Provide at least one hour of food after recruitment. Open Services to buy food."
            : max == 0 ? "Earn copper by studying or exchange a higher-value coin in Wallet."
            : "";
    }

    private static string RecruitLabel(int quantity, ResidentKind kind) =>
        $"Recruit {quantity} · {Text.Price(new(quantity * kind.CopperCost))}";

    private async void OnRecruit(object sender, RoutedEventArgs e)
    {
        int quantity = (sender as Button)?.Tag switch { int maximum => maximum, "1" => 1, "5" => 5, _ => 0 };
        if (quantity > 0 && ResidentType.SelectedItem is ComboBoxItem { Tag: ResidentKind kind })
            await Run(new RecruitResidents(quantity, kind.Id), $"Recruited {Text.Quantity(quantity, "resident")}.");
    }

    private void UpdateEra(CitySnapshot city, WorldView world, EraRule era, bool renderRequirements)
    {
        ShowGoals(world, city.Wallet);
        if (world.Era == Era.Future)
        {
            EraNext.Text = "You've reached the final era";
            Requirements.Children.Clear();
            AdvanceButton.Visibility = Visibility.Collapsed;
            AdvanceHint.Text = $"Capacity: {world.PlotLimit} lots.";
            return;
        }
        EraRule next = WorldRules.For(world.Era + 1);
        EraNext.Text = $"Advance to {next.Name}  ·  {next.PlotLimit} lots";
        if (renderRequirements)
        {
            Requirements.Children.Clear();
            foreach (EraRequirementView goal in world.Requirements)
            {
                CatalogItem? item = Text.Item(goal.CatalogId);
                var card = new StackPanel();
                card.Children.Add(Sprite(goal.CatalogId, Condition.Intact, true, 75, 52));
                card.Children.Add(Label(item?.Name ?? goal.CatalogId, "#ECF0E8"));
                card.Children.Add(IconText(goal.Built >= goal.Required ? "\uE73E" : "\uE823",
                    $"{Math.Min(goal.Built, goal.Required)} / {goal.Required} intact", goal.Built >= goal.Required ? ValidInk : null));
                var meter = new ProgressBar { Style = (Style)FindResource("CityMeter"), Margin = new Thickness(0, 6, 0, 0) };
                AutomationProperties.SetName(meter, $"Intact {item?.Name ?? goal.CatalogId}");
                SetMeter(meter, goal.Built, goal.Required);
                card.Children.Add(meter);
                Requirements.Children.Add(new Border
                {
                    Background = Brush("#253B43"), CornerRadius = new CornerRadius(5), Child = card,
                    Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(8)
                });
            }
        }
        bool ready = world.Advancement?.Ready == true && world.Requirements.All(goal => goal.Built >= goal.Required);
        AdvanceButton.Visibility = Visibility.Visible;
        AdvanceButton.Content = $"Advance to {next.Name} · {Text.Price(era.AdvancePrice)}";
        AdvanceButton.IsEnabled = ready && city.Wallet.Covers(era.AdvancePrice) && !IsDrill;
        string currentResource = WorldRules.FuelFor(world.Era)?.Name ?? "Electricity";
        string nextResource = WorldRules.FuelFor(next.Era)?.Name ?? "Electricity";
        AdvanceHint.Text = !ready ? "Complete the remaining city goals above."
            : !city.Wallet.Covers(era.AdvancePrice) ? Text.Missing(city.Wallet, era.AdvancePrice)
            : currentResource != nextResource ? $"All buildings will use {nextResource.ToLowerInvariant()}. Your reserve keeps its pack value." : "";
    }

    private void UpdateEraOptions(WorldView world)
    {
        RiotTestButton.Content = world.Era < Era.Industrial ? "Fuel shortage and riot" : "Blackout and riot";
        EraPicker.ItemsSource = WorldRules.Eras.Where(era => era.Era <= world.Era).Reverse().ToArray();
        Roadmap.Children.Clear();
        foreach (EraRule step in WorldRules.Eras)
        {
            bool current = step.Era == world.Era;
            bool locked = step.Era > world.Era;
            WorldCatalogItem home = WorldRules.Catalog.First(item => item.Era == step.Era && item.Building.Kind == BuildingKind.Housing);
            var scene = new StackPanel();
            scene.Children.Add(Sprite(home.Building.Id, Condition.Intact, !locked, 61, 43, opacity: locked ? 0.7 : 1));
            scene.Children.Add(Label(step.Name, current ? SelectedInk : "#ECF0E8", TextAlignment.Center));
            scene.Children.Add(Label(current ? "Current" : locked ? "Locked" : "Unlocked", current ? SelectedInk : null, TextAlignment.Center, 11));
            var chip = new Border
            {
                Width = 104, Background = Brush(current ? "#34413C" : "#14242D"), CornerRadius = new CornerRadius(5),
                BorderThickness = new Thickness(1), BorderBrush = Brush(current ? SelectedInk : "#3B5359"),
                Padding = new Thickness(6), Margin = new Thickness(0, 0, 7, 8), Child = scene
            };
            Roadmap.Children.Add(chip);
        }
        WorldEventRule[] rules = WorldRules.Events.Where(rule => rule.Era == world.Era).ToArray();
        EventRules.Text = string.Join("\n\n", rules.Select(rule =>
            $"{SeverityName(rule.Severity)} · {rule.Name}\nWarning: {Duration(rule.Warning)} · Maximum duration: {Duration(rule.Timing.Duration)}\n" +
            $"Response time: {Duration(rule.Timing.DamageDelay)}. Damage to the same building is spaced at least {Duration(rule.Timing.DamageInterval)} apart."));
        if (!allowDrills || game.HasTestControls)
            return;
        DrillOptions.Children.Clear();
        foreach (WorldEventRule rule in rules)
        {
            var button = new Button { Content = Label(rule.Name, "#F3E9DA"), HorizontalContentAlignment = HorizontalAlignment.Left };
            button.Click += async (_, _) => await Run(new StartWorldDrill(rule.Id), $"Started {rule.Name}.");
            DrillOptions.Children.Add(button);
        }
    }

    private void UpdateIncident(CitySnapshot city, WorldView world, WorldView? previous)
    {
        WorldEventView? incident = world.Event;
        WorldEventView? last = world.LastEvent;
        // A drill keeps its banner through the outcome phase, until the player ends it.
        AlertCard.Visibility = incident is null && !IsDrill ? Visibility.Collapsed : Visibility.Visible;
        if (incident is null && IsDrill)
            AlertText.Text = "Drill in progress";
        if (incident is not null)
        {
            string state = incident.Stage == WorldEventStage.Warning
                ? $"Starts in {Remaining(incident.StartsAt, incident.ObservedAt)}. First possible damage in {Remaining(incident.FirstDamageAt, incident.ObservedAt)}."
                : incident.ObservedAt < incident.FirstDamageAt
                    ? $"{Remaining(incident.FirstDamageAt, incident.ObservedAt)} left to respond."
                    : $"Attack underway · up to {Remaining(incident.RetreatAt, incident.ObservedAt)} left.";
            AlertText.Text = incident.Drill ? "Drill in progress" : incident.Stage == WorldEventStage.Warning ? "Incoming incident" : "Incident active";
            EventTitle.Text = incident.Name;
            EventDetails.Text = state;
        }
        else
        {
            EventTitle.Text = last is not null ? $"Outcome · {last.Name}" : "No active incidents";
            EventDetails.Text = city.NextNoticeAt is { } due
                ? (due > world.ObservedAt ? $"Earliest warning · {Text.When(due)}." : "Warning window open.") +
                    (world.NoticeStudyMinutesRemaining > 0 ? $" Complete another {world.NoticeStudyMinutesRemaining / 60m:0.##} focus hours." : "")
                : last is null ? "Incidents can occur after residents move in." : "";
        }
        UpdateIncidentMetrics(incident ?? last, previous?.Event ?? previous?.LastEvent);
        DrillOptions.IsEnabled = TestEvents.IsEnabled = !IsDrill && world.Population > 0;
        EndDrillButton.Visibility = IsDrill ? Visibility.Visible : Visibility.Collapsed;
        TestPlayback.Visibility = IsDrill ? Visibility.Visible : Visibility.Collapsed;
        SkipWarningButton.IsEnabled = incident?.Stage == WorldEventStage.Warning;
        FinishTestButton.IsEnabled = incident is not null;
    }

    private static string Remaining(DateTimeOffset deadline, DateTimeOffset at) =>
        Duration(deadline > at ? deadline - at : TimeSpan.Zero);

    private static string Duration(TimeSpan value) => value.TotalSeconds < 60
        ? $"{Math.Ceiling(value.TotalSeconds)} sec" : Text.Duration((long)value.TotalMilliseconds);

    private void UpdateIncidentMetrics(WorldEventView? episode, WorldEventView? previous)
    {
        if (IncidentCounts(episode) == IncidentCounts(previous))
            return;
        EventMetrics.Children.Clear();
        if (episode is null)
            return;
        EventMetrics.Children.Add(MetricChip("\uE80F", Text.Quantity(episode.BuildingsHit, "damaged building")));
        EventMetrics.Children.Add(MetricChip("\uE804", Text.Quantity(episode.VehiclesHit, "damaged public vehicle")));
        EventMetrics.Children.Add(MetricChip("\uE716", $"Civilian casualties · {episode.CivilianLosses}"));
        EventMetrics.Children.Add(MetricChip("\uEA18", $"{episode.EnemiesStopped} attackers stopped"));

        static (int, int, int, int)? IncidentCounts(WorldEventView? value) => value is null ? null
            : (value.BuildingsHit, value.VehiclesHit, value.CivilianLosses, value.EnemiesStopped);
    }

    private static string SeverityName(Severity severity) => severity switch
    {
        Severity.Minor => "Minor", Severity.Major => "Major", _ => "Critical"
    };

    internal void PublishStreetSelection()
    {
        if (snapshot is not { World: { } world } city || selectedPlot is not { } plot || !StreetTab.IsSelected)
        {
            StreetSelectionChanged?.Invoke(null);
            return;
        }

        BuildingView? building = BuildingAt(city, plot);
        (int? destination, bool fits) = PlacementPreview(city, world);
        if (destination is { } target && placement is { } option)
        {
            CatalogItem item = option.Item;
            var preview = new BuildingView(item.Id, item.Id, target, item.Lots, item.Load, item.Households,
                building?.Condition ?? Condition.Intact, city.Districts[0].HasPower, null);
            StreetSelectionChanged?.Invoke(new(target, item.Lots, fits, preview));
        }
        else
            StreetSelectionChanged?.Invoke(new(building?.Lot ?? plot, building?.Lots ?? 1));
    }

    private async Task<bool> Run(GameCommand command, string success)
    {
        if (busy)
            return false;
        busy = true;
        WorldTabs.IsEnabled = false;
        try
        {
            CommandResult result = await game.ExecuteAsync(command);
            SetMessage(result.Success ? success : result.Code switch
            {
                "plot_unavailable" => "Only the next lot is available to buy.",
                "plot_not_owned" => "Buy enough land before building.",
                "era_locked" => "Unlock this era first.",
                "era_requirements" => "Complete the required buildings.",
                "upgrade_unavailable" => "This building can't be upgraded yet.",
                "drill_controls_unavailable" => "Time controls are available only in Test mode.",
                "drill_active" => "End the drill before changing the city.",
                "drill_unavailable" => "This drill needs a populated demo city.",
                "reserve_limit" => "The reserve needs more room for another pack.",
                _ => Text.Error(result.Code)
            });
            return result.Success;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            SetMessage($"Could not complete the action. {exception.Message}");
            return false;
        }
        finally
        {
            busy = false;
            WorldTabs.IsEnabled = true;
            if (game.Latest is { } latest)
                Apply(latest);
        }
    }

    private async Task LoadHistory()
    {
        if (loadingHistory || snapshot is not { } city)
            return;
        loadingHistory = true;
        try
        {
            var entries = await game.HistoryAsync(null, 20);
            History.Text = string.Join("\n", entries.Select(entry =>
                $"{Text.When(entry.At)}  {Text.Event(entry.EventType)} " +
                (entry.EventType == "food_shortage_loss"
                    ? $"{entry.Data.GetProperty("lost")} lost · {entry.Data.GetProperty("population")} remaining"
                    : Text.Delta(entry.Delta))));
            historyVersion = city.HistoryVersion;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            History.Text = $"Could not read the city log. {exception.Message}";
        }
        finally
        {
            loadingHistory = false;
        }
    }

    private void OnWalletShortcut(object sender, RoutedEventArgs e) => OpenWallet();
    private void OnPopulationShortcut(object sender, RoutedEventArgs e) => ResidentsTab.IsSelected = true;
    internal void OpenWallet() => WalletTab.IsSelected = true;

    internal void OpenPage(HomePanel.CityPage page) => (page switch
    {
        HomePanel.CityPage.Services => ServiceTab,
        HomePanel.CityPage.Incidents => EventTab,
        HomePanel.CityPage.Eras => EraTab,
        _ => StreetTab
    }).IsSelected = true;

    private void SetMessage(string value)
    {
        Message.Text = value;
        MessageBar.Visibility = value.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }
    private void OnAlert(object sender, RoutedEventArgs e) => EventTab.IsSelected = true;
    private async void OnHistoryExpanded(object sender, RoutedEventArgs e) => await LoadHistory();
    private void OnTabChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, WorldTabs) || snapshot is null)
            return;
        SetMessage("");
        if (EventTab.IsSelected && historyVersion != snapshot.HistoryVersion)
            _ = LoadHistory();
        PublishStreetSelection();
    }

    private async void OnAdvance(object sender, RoutedEventArgs e) => await Run(new AdvanceEra(), "Unlocked the next era.");
    private async void OnPower(object sender, RoutedEventArgs e)
    {
        if (snapshot?.World is not { } world)
            return;
        string unit = WorldRules.FuelFor(world.Era)?.Unit ?? "EU";
        await Run(new BuyUtilityPack(1), $"Added {WorldRules.UtilityPackUnits(world.Era):N0} {unit}.");
    }
    private async void OnSupply(object sender, RoutedEventArgs e) => await Run(new BuySupplies(1), "Added one supply crate.");
    private async void OnVehicle(object sender, RoutedEventArgs e) => await Run(new RepairVehicle(), "Repaired one public vehicle.");
    private async void OnTestEvent(object sender, RoutedEventArgs e)
    {
        if (snapshot?.World is not { } world || sender is not FrameworkElement { Tag: string scenario })
            return;
        WorldEventRule? rule = scenario switch
        {
            "riot" => WorldRules.Events.First(item => item.Era == world.Era && item.Kind == WorldEventKind.Riot),
            _ when scenario.StartsWith("raid:", StringComparison.Ordinal) &&
                Enum.TryParse(scenario.AsSpan("raid:".Length), out Severity severity) =>
                WorldRules.Events.First(item => item.Era == world.Era && item.Kind == WorldEventKind.Raid && item.Severity == severity),
            _ => WorldRules.Events.FirstOrDefault(item => item.Id == scenario)
        };
        if (rule is not null)
            await Run(new StartWorldDrill(rule.Id), $"Started {rule.Name}.");
    }
    private async void OnSkipWarning(object sender, RoutedEventArgs e) =>
        await Run(new AdvanceWorldDrill(DrillCheckpoint.Combat), "Skipped to the attack.");
    private async void OnFinishTest(object sender, RoutedEventArgs e) =>
        await Run(new AdvanceWorldDrill(DrillCheckpoint.Outcome), "Skipped to the outcome.");
    private async void OnEndTest(object sender, RoutedEventArgs e) =>
        await Run(new EndWorldDrill(), "Restored the city to its pre-drill state.");
    private async void OnAutoTopUp(object sender, RoutedEventArgs e) =>
        await Run(new SetAutoTopUp(AutoTopUp.IsChecked == true), "Updated auto-refill.");
}
