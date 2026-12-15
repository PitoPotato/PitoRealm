using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;
using Condition = PitoRealm.Core.Condition;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class WorldPanel
{
    private const string SelectedInk = "#FED58D";
    private const string ValidInk = "#87CAAC";
    private const string InvalidInk = "#EA9990";

    private readonly CityPainter spritePainter = new();
    private readonly Dictionary<(string? Id, Condition Condition, bool Powered, bool Locked), BitmapSource> sprites = new();
    private readonly Dictionary<(Era, string?, Condition, bool, bool), BitmapSource> portraits = new();
    private readonly Dictionary<string, SolidColorBrush> brushes = new(StringComparer.Ordinal);
    private int? selectedPlot;
    private int? moveDestination;
    private int plotsPerPage = 7;
    private int firstVisiblePlot;
    private Era catalogueEra;
    private bool choosingUpgrade;
    private string? removalCandidate;
    private PlacementChoice? placement;

    private enum PlacementKind { Build, Blueprint, Move, Upgrade }
    private sealed record PlacementChoice(PlacementKind Kind, CatalogItem Item, string? ReferenceId = null);

    internal void SelectPlot(int plot)
    {
        if (busy || snapshot is not { World: { } world } || plot < 0 || plot >= MapPlotCount(world))
            return;
        bool tileFocused = Keyboard.FocusedElement is Button button && PlotTiles.Children.Contains(button);
        if (placement?.Kind == PlacementKind.Move)
        {
            moveDestination = plot;
            RevealOnStreet(plot);
        }
        else
        {
            BuildingView? prior = selectedPlot is { } previous ? BuildingAt(snapshot, previous) : null;
            BuildingView? next = BuildingAt(snapshot, plot);
            if (prior?.Id != next?.Id || (selectedPlot >= world.OwnedPlots) != (plot >= world.OwnedPlots))
            {
                ClearSelectionAction();
                StreetScroll.ScrollToTop();
            }
            RevealPlot(plot);
        }
        StreetTab.IsSelected = true;
        CityScroll.ScrollToTop();
        UpdatePlots();
        PublishStreetSelection();
        if (tileFocused)
            PlotTiles.Children.OfType<Button>().FirstOrDefault(tile => tile.Tag is int index && index == plot)?.Focus();
    }

    private static int MapPlotCount(WorldView world) => Math.Min(world.PlotLimit, world.OwnedPlots + 1);

    private static int FirstPlot(CitySnapshot city, WorldView world) =>
        Enumerable.Range(0, world.OwnedPlots).FirstOrDefault(plot => BuildingAt(city, plot) is null, 0);

    private void RevealPlot(int plot)
    {
        selectedPlot = plot;
        RevealOnStreet(plot);
    }

    private void RevealOnStreet(int plot)
    {
        if (snapshot?.World is { } world && (plot < firstVisiblePlot || plot >= firstVisiblePlot + plotsPerPage))
            firstVisiblePlot = Math.Min(plot / plotsPerPage * plotsPerPage, Math.Max(0, MapPlotCount(world) - plotsPerPage));
    }

    private void ResizeStreet(int pageSize)
    {
        if (plotsPerPage == pageSize)
            return;
        plotsPerPage = pageSize;
        if (snapshot?.World is not { } world || selectedPlot is not { } selection)
            return;
        firstVisiblePlot = Math.Min(firstVisiblePlot, Math.Max(0, MapPlotCount(world) - plotsPerPage));
        RevealOnStreet(moveDestination ?? selection);
        UpdatePlots();
    }

    private static BuildingView? BuildingAt(CitySnapshot city, int plot) =>
        city.Districts[0].Buildings.FirstOrDefault(building => building.Lot is { } start &&
            start <= plot && plot < start + building.Lots);

    private void OnPreviousPlots(object sender, RoutedEventArgs e) => TurnPage(-plotsPerPage);
    private void OnNextPlots(object sender, RoutedEventArgs e) => TurnPage(plotsPerPage);

    private void TurnPage(int offset)
    {
        if (snapshot?.World is not { } world)
            return;
        firstVisiblePlot = Math.Clamp(firstVisiblePlot + offset, 0, Math.Max(0, MapPlotCount(world) - plotsPerPage));
        if (placement?.Kind != PlacementKind.Move)
        {
            ClearSelectionAction();
            selectedPlot = firstVisiblePlot;
            StreetScroll.ScrollToTop();
        }
        else
            moveDestination = null;
        UpdatePlots();
        PublishStreetSelection();
    }

    private void UpdatePlots()
    {
        if (snapshot is not { World: { } world } city || selectedPlot is not { } plot)
            return;
        BuildingView? building = BuildingAt(city, plot);
        if (placement is { Kind: PlacementKind.Move or PlacementKind.Upgrade } choice && building?.Id != choice.ReferenceId)
            ClearSelectionAction();
        if (placement is { } planned && PlacementPreview(city, world).Plot is { } start)
        {
            int previewEnd = Math.Min(start + planned.Item.Lots, MapPlotCount(world));
            firstVisiblePlot = Math.Clamp(firstVisiblePlot,
                Math.Max(0, previewEnd - plotsPerPage), start);
        }
        int? focusedPlot = Keyboard.FocusedElement is Button { Tag: int focused } button && PlotTiles.Children.Contains(button)
            ? focused : null;
        PaintPlotButtons(city, world, building);
        PropertyButtons.Children.Clear();
        ManagementCards.Children.Clear();
        SelectionStats.Children.Clear();
        Catalogue.Visibility = Plans.Visibility = Management.Visibility = Visibility.Collapsed;
        CatalogueBack.Visibility = Visibility.Collapsed;
        PlacementHint.Text = "";
        bool powered = city.Districts[0].HasPower;

        if (plot >= world.OwnedPlots)
        {
            SetSelection($"Lot {plot + 1}", "Locked land", "", null, Condition.Intact, powered, locked: true);
            SelectionStats.Children.Add(IconText("\uE72E", "Outside the city boundary", SelectedInk));
            ShowManagement("Expand the street");
            AddManagementCard("Buy land", "Open one more building lot", "\uE710", () => BuyLot(plot), world.NextPlotPrice,
                enabled: !IsDrill && city.Wallet.Covers(world.NextPlotPrice));
            PlacementHint.Text = IsDrill ? "End the drill to buy land."
                : city.Wallet.Covers(world.NextPlotPrice) ? "" : Text.Missing(city.Wallet, world.NextPlotPrice);

            async Task BuyLot(int lot)
            {
                if (await Run(new BuyLand(lot), $"Opened lot {lot + 1}."))
                    SelectPlot(lot);
            }
        }
        else if (building is { } occupant)
            ShowProperty(city, world, occupant);
        else
            ShowEmptyPlot(city, world, plot);

        SelectionStats.Visibility = SelectionStats.Children.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        SelectionDetails.Visibility = SelectionDetails.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        PlacementHint.Visibility = PlacementHint.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        PropertyButtons.Visibility = PropertyButtons.Children.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        if (focusedPlot is { } restore)
            PlotTiles.Children.OfType<Button>().FirstOrDefault(tile => tile.Tag is int index && index == restore)?.Focus();
    }

    private void PaintPlotButtons(CitySnapshot city, WorldView world, BuildingView? selectedBuilding)
    {
        int limit = Math.Min(firstVisiblePlot + plotsPerPage, MapPlotCount(world));
        string range = limit == firstVisiblePlot + 1 ? $"Lot {limit}" : $"Lots {firstVisiblePlot + 1}–{limit}";
        StreetRange.Text = $"{range}  /  {world.OwnedPlots} owned";
        AutomationProperties.SetName(PlotTiles, range);
        PreviousPlots.IsEnabled = firstVisiblePlot > 0;
        NextPlots.IsEnabled = limit < MapPlotCount(world);
        PlotTiles.Children.Clear();
        PlotTiles.Columns = Math.Max(1, limit - firstVisiblePlot);
        (int? preview, bool fits) = PlacementPreview(city, world);
        for (int plot = firstVisiblePlot; plot < limit; plot++)
        {
            int tile = plot;
            BuildingView? building = BuildingAt(city, plot);
            bool locked = plot >= world.OwnedPlots;
            bool candidate = preview is { } start && plot >= start && plot < start + placement!.Item.Lots;
            bool ghost = plot == preview;
            bool continuation = candidate && !ghost ||
                !candidate && building?.Lot is { } origin && origin < plot && plot > firstVisiblePlot;
            bool selected = selectedPlot == plot || building is not null && selectedBuilding?.Id == building.Id;
            string title = candidate ? fits ? "Preview" : "Blocked" : locked ? "Buy land" : building is null ? "Empty lot" : Text.ItemName(building.CatalogId);
            string? color = candidate ? fits ? ValidInk : InvalidInk : selected ? SelectedInk : building?.Condition switch
            {
                Condition.Critical or Condition.Ruined => InvalidInk,
                Condition.Damaged or Condition.Severe => SelectedInk,
                _ => null
            };
            var content = new Grid();
            var number = Label($"{plot + 1}", color, size: 11);
            number.HorizontalAlignment = HorizontalAlignment.Left;
            number.VerticalAlignment = VerticalAlignment.Top;
            content.Children.Add(number);
            FrameworkElement art;
            if (ghost)
                art = Sprite(placement!.Item.Id, selectedBuilding?.Condition ?? Condition.Intact,
                    city.Districts[0].HasPower, 48, 38, opacity: 0.78);
            else if (continuation)
                art = Icon("\uE71B", color, 17);
            else
                art = Sprite(building?.CatalogId, building?.Condition ?? Condition.Intact,
                    city.Districts[0].HasPower, 48, 38, locked);
            art.HorizontalAlignment = HorizontalAlignment.Center;
            art.VerticalAlignment = VerticalAlignment.Center;
            art.Margin = new Thickness(0, 0, 0, 10);
            content.Children.Add(art);

            if (candidate || locked || building is { Condition: not Condition.Intact })
            {
                var signal = Icon(candidate ? fits ? "\uE73E" : "\uE7BA" : locked ? "\uE72E" : "\uE7BA", color, 11);
                signal.HorizontalAlignment = HorizontalAlignment.Right;
                signal.VerticalAlignment = VerticalAlignment.Top;
                content.Children.Add(signal);
            }
            var tileStatus = Label(title, color, TextAlignment.Center, 10);
            tileStatus.TextTrimming = TextTrimming.CharacterEllipsis;
            tileStatus.TextWrapping = TextWrapping.NoWrap;
            tileStatus.VerticalAlignment = VerticalAlignment.Bottom;
            content.Children.Add(tileStatus);
            string summary = candidate ? $"{placement!.Item.Name} · {title}"
                : building is null ? title : $"{title} · {Text.ConditionName(building.Condition)}" + (continuation ? " · continued" : "");
            var button = new Button
            {
                Style = (Style)FindResource("PlotCard"), Content = content, Tag = plot, ToolTip = $"Lot {plot + 1} · {summary}"
            };
            if (candidate || selected)
            {
                button.BorderBrush = Brush(candidate ? fits ? ValidInk : InvalidInk : SelectedInk);
                button.Background = Brush(candidate ? fits ? "#1D3936" : "#3A2B31" : "#34413C");
            }
            AutomationProperties.SetName(button, $"Lot {plot + 1}, {summary}{(selected ? ", selected" : "")}");
            button.Click += (_, _) => SelectPlot(tile);
            PlotTiles.Children.Add(button);
        }
    }

    private void ShowEmptyPlot(CitySnapshot city, WorldView world, int plot)
    {
        SetSelection($"Lot {plot + 1}", "Empty lot", "Select a building to preview its footprint.",
            null, Condition.Intact, city.Districts[0].HasPower);
        if (placement is { Kind: PlacementKind.Build or PlacementKind.Blueprint })
            ShowPlacement(city, world);
        PopulateCatalog(city, world, null);
        PlanCards.Children.Clear();
        foreach (BlueprintView plan in city.Blueprints.Where(plan => plan.PlacedBuildingId is null))
        {
            if (Text.Item(plan.CatalogId) is { } item)
                PlanCards.Children.Add(BuildingCard(new(PlacementKind.Blueprint, item, plan.Id), plan.Id == placement?.ReferenceId));
        }
        Plans.Visibility = PlanCards.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        Plans.Header = $"Owned blueprints ({PlanCards.Children.Count})";
        if (IsDrill)
            PlacementHint.Text = "End the drill to build in the city.";
    }

    private void ShowProperty(CitySnapshot city, WorldView world, BuildingView building)
    {
        int plot = building.Lot!.Value;
        CatalogItem? item = Text.Item(building.CatalogId);
        SetSelection(LotRange(plot, building.Lots), Text.ItemName(building.CatalogId), "",
            building.CatalogId, building.Condition, city.Districts[0].HasPower);
        if (placement?.Kind == PlacementKind.Move)
        {
            ShowManagement("Move building");
            ManagementCards.Children.Add(ManagementTile("From", LotRange(plot, building.Lots), "\uE81D"));
            ManagementCards.Children.Add(ManagementTile("To", moveDestination is { } destination
                ? LotRange(destination, building.Lots) : "Select a lot above", "\uE7B7"));
            ShowPlacement(city, world);
            return;
        }

        var condition = (intact: building.Condition == Condition.Intact, ruined: building.Condition == Condition.Ruined);
        SelectionStats.Children.Add(IconText(condition.intact ? "\uE73E" : "\uE7BA", Text.ConditionName(building.Condition),
            condition.intact ? ValidInk : condition.ruined ? InvalidInk : SelectedInk));
        if (item is not null)
            AddBuildingStats(item, building.Condition);

        if (choosingUpgrade || placement?.Kind == PlacementKind.Upgrade)
        {
            PopulateCatalog(city, world, building);
            if (placement is not null)
                ShowPlacement(city, world);
            return;
        }

        if (removalCandidate == building.Id)
        {
            ShowManagement("Demolish building?");
            var itemToRemove = Text.Item(building.CatalogId)!;
            bool overflow = itemToRemove.Kind == BuildingKind.Pantry &&
                world.Food.Stored > world.Food.Capacity + world.Food.Pack - FoodRules.Yield(itemToRemove, building.Condition);
            PlacementHint.Text = overflow ? "Use some food or build another store before removing this one."
                : "Demolition clears the occupied lots.";
            AddManagementCard("Confirm demolition", "Clear this building from the street", "\uE74D", async () =>
            {
                removalCandidate = null;
                if (await Run(new DemolishBuilding(building.Id), "Building demolished."))
                    SelectPlot(plot);
                else
                    UpdatePlots();
            }, enabled: !IsDrill && !overflow, accent: InvalidInk);
            AddManagementCard("Keep building", "Return to building actions", "\uE72B", () =>
            {
                CancelPlotAction();
                return Task.CompletedTask;
            });
            ManagementCards.Children.OfType<Button>().LastOrDefault()?.Focus();
            return;
        }

        ShowManagement("Manage building");
        if (!condition.intact)
        {
            Coins price = WorldRules.RepairPrice(building.Condition);
            AddManagementCard("Repair", "Fully restore this building", "\uE90F", async () =>
                await Run(new RepairBuilding(building.Id), "Building fully repaired."), price,
                enabled: !IsDrill && city.Wallet.Covers(price));
            if (!city.Wallet.Covers(price))
                PlacementHint.Text = Text.Missing(city.Wallet, price);
        }
        if (building.EntitlementId is null && !condition.ruined &&
            WorldRules.Catalog.Any(profile => WorldRules.IsUpgrade(building.CatalogId, profile, world.Era)))
            AddManagementCard("Upgrade", "Compare replacements from later eras", "\uE70E", () =>
            {
                choosingUpgrade = true;
                UpdatePlots();
                StreetScroll.ScrollToTop();
                BuildingCards.Children.OfType<Button>().FirstOrDefault()?.Focus();
                return Task.CompletedTask;
            }, enabled: !IsDrill);
        if (item is not null)
            AddManagementCard("Move", "Choose another lot on the street", "\uE7B7", () =>
            {
                ChoosePlacement(new(PlacementKind.Move, item, building.Id));
                return Task.CompletedTask;
            }, new Coins(1), enabled: !IsDrill && city.Wallet.Copper > 0);
        AddManagementCard("Demolish…", "Free the lots this building occupies", "\uE74D", () =>
        {
            removalCandidate = building.Id;
            UpdatePlots();
            return Task.CompletedTask;
        }, enabled: !IsDrill, accent: InvalidInk);
        if (IsDrill)
            PlacementHint.Text = "End the drill to change this building.";
    }

    private void PopulateCatalog(CitySnapshot city, WorldView world, BuildingView? upgrading)
    {
        Catalogue.Visibility = Visibility.Visible;
        CatalogueTitle.Text = upgrading is null ? "Build on this street" : "Upgrade options";
        if (upgrading is not null)
            CatalogueBack.Visibility = Visibility.Visible;
        EraFilters.Children.Clear();
        bool showFilters = upgrading is null && world.Era > Era.Primitive;
        EraFilterBar.Visibility = showFilters ? Visibility.Visible : Visibility.Collapsed;
        if (showFilters)
        {
            EraPicker.SelectedValue = catalogueEra;
            foreach (EraRule era in WorldRules.Eras.Where(rule => rule.Era <= world.Era).Reverse())
                AddEraFilter(era);
        }
        BuildingCards.Children.Clear();
        foreach (WorldCatalogItem profile in WorldRules.Catalog.Where(profile => upgrading is null
                     ? profile.Era == catalogueEra : WorldRules.IsUpgrade(upgrading.CatalogId, profile, world.Era)))
        {
            var choice = new PlacementChoice(upgrading is null ? PlacementKind.Build : PlacementKind.Upgrade, profile.Building, upgrading?.Id);
            BuildingCards.Children.Add(BuildingCard(choice, choice == placement, upgrading is null ? null : profile.Era));
        }
    }

    private void OnCloseUpgrades(object sender, RoutedEventArgs e)
    {
        CancelPlotAction();
        StreetScroll.ScrollToTop();
    }

    private void AddEraFilter(EraRule era)
    {
        var button = new Button { Content = era.Name, MinHeight = 34, Padding = new Thickness(10, 4, 10, 4) };
        if (era.Era == catalogueEra)
        {
            button.BorderBrush = Brush(SelectedInk);
            button.BorderThickness = new Thickness(0, 0, 0, 2);
            button.Foreground = Brush(SelectedInk);
        }
        AutomationProperties.SetName(button, $"Browse {era.Name}{(era.Era == catalogueEra ? ", selected" : "")}");
        button.Click += (_, _) =>
        {
            BrowseEra(era.Era);
            EraFilters.Children.OfType<Button>().FirstOrDefault(filter => Equals(filter.Content, era.Name))?.Focus();
        };
        EraFilters.Children.Add(button);
    }

    private void OnEraPickerChanged(object sender, SelectionChangedEventArgs e)
    {
        if (EraPicker.SelectedValue is Era era)
            BrowseEra(era);
    }

    private void BrowseEra(Era era)
    {
        if (era == catalogueEra)
            return;
        catalogueEra = era;
        placement = null;
        UpdatePlots();
        PublishStreetSelection();
    }

    private Button BuildingCard(PlacementChoice choice, bool active, Era? era = null)
    {
        CatalogItem item = choice.Item;
        Coins price = PlacementPrice(choice);
        var (category, icon, ink) = Category(item);
        var content = new StackPanel();
        var art = new Grid { Background = Brush("#192A33"), Height = 72, ClipToBounds = true, Margin = new Thickness(0, 0, 0, 7) };
        art.Children.Add(Sprite(item.Id, Condition.Intact, true, 90, 72));
        var kind = Icon(icon, ink);
        kind.HorizontalAlignment = HorizontalAlignment.Left;
        kind.VerticalAlignment = VerticalAlignment.Top;
        kind.Margin = new Thickness(6);
        art.Children.Add(kind);
        if (active)
        {
            var check = Icon("\uE73E", SelectedInk);
            check.HorizontalAlignment = HorizontalAlignment.Right;
            check.VerticalAlignment = VerticalAlignment.Top;
            check.Margin = new Thickness(6);
            art.Children.Add(check);
        }
        content.Children.Add(art);
        TextBlock title = Label(item.Name, "#ECF0E8", size: 14);
        title.FontWeight = FontWeights.Normal;
        title.FontFamily = PanelPalette.PixelFont;
        title.MinHeight = 34;
        content.Children.Add(title);
        content.Children.Add(new Viewbox
        {
            Child = CoinRow(price), Height = 20, HorizontalAlignment = HorizontalAlignment.Left,
            Stretch = System.Windows.Media.Stretch.Uniform, StretchDirection = StretchDirection.DownOnly
        });
        content.Children.Add(IconText("\uF0E2", Text.Quantity(item.Lots, "lot")));
        var benefit = BuildingPerk(item) is { } perk
            ? IconText(icon, perk, ink)
            : IconText("\uE716", Text.Quantity(WorldRules.ResidentSlots(item), "resident slot"));
        benefit.Margin = new Thickness(0, 6, 0, 0);
        content.Children.Add(benefit);
        if (UtilityEffect(item) is { } utility)
            content.Children.Add(Label(utility, size: 11));
        if (era is { } targetEra)
            content.Children.Add(Label(WorldRules.For(targetEra).Name, size: 11));
        // Say on the card itself whether the wallet can pay, so players need not pick a building to find out.
        string? shortfall = snapshot is { } current ? Text.Shortfall(current.Wallet, price) : null;
        if (shortfall is not null)
        {
            TextBlock need = Label(shortfall, InvalidInk, size: 11);
            need.FontWeight = FontWeights.SemiBold;
            need.Margin = new Thickness(0, 6, 0, 0);
            content.Children.Add(need);
        }
        var button = new Button
        {
            Style = (Style)FindResource("BuildCard"), Content = content, IsEnabled = !IsDrill, Tag = choice,
            ToolTip = $"{item.Name} · {category}\n{Text.Price(price)} · {Text.Quantity(item.Lots, "lot")}\n{BuildingEffect(item)}"
        };
        if (active)
        {
            button.BorderBrush = Brush(SelectedInk);
            button.Background = Brush("#34413C");
        }
        else if (shortfall is not null)
            button.Opacity = 0.82;
        AutomationProperties.SetName(button, $"{item.Name}, {category}, {Text.Price(price)}, needs {Text.Quantity(item.Lots, "lot")}" +
            (shortfall is null ? "" : $", {shortfall}") + (active ? ", selected" : ""));
        button.Click += (_, _) => ChoosePlacement(choice);
        return button;
    }

    private void ChoosePlacement(PlacementChoice choice)
    {
        SetMessage("");
        placement = choice;
        moveDestination = null;
        UpdatePlots();
        PublishStreetSelection();
        if (choice.Kind == PlacementKind.Move)
            PlotTiles.Children.OfType<Button>().FirstOrDefault()?.Focus();
        else
            PropertyButtons.Children.OfType<Button>().FirstOrDefault(button => button.IsEnabled)?.Focus();
    }

    private void ShowPlacement(CitySnapshot city, WorldView world)
    {
        PlacementChoice choice = placement!;
        (int? plot, bool fits) = PlacementPreview(city, world);
        Coins price = PlacementPrice(choice);
        string verb = choice.Kind switch
        {
            PlacementKind.Blueprint => "Rebuild",
            PlacementKind.Move => "Move",
            PlacementKind.Upgrade => "Upgrade",
            _ => "Build"
        };
        BuildingView? existing = selectedPlot is { } source ? BuildingAt(city, source) : null;
        SetSelection(plot is { } target ? LotRange(target, choice.Item.Lots) : "Placement preview", choice.Item.Name, choice.Kind switch
        {
            PlacementKind.Upgrade => "Keeps the building's current damage level.",
            _ => ""
        }, choice.Item.Id, existing?.Condition ?? Condition.Intact, city.Districts[0].HasPower);
        SelectionStats.Children.Clear();
        AddBuildingStats(choice.Item, existing?.Condition ?? Condition.Intact);
        if (choice.Kind != PlacementKind.Move && choice.Item.Kind is BuildingKind.Farm or BuildingKind.Pantry)
        {
            int delta = FoodRules.Yield(choice.Item, existing?.Condition ?? Condition.Intact) -
                (choice.Kind == PlacementKind.Upgrade && existing != null ? FoodRules.Yield(Text.Item(existing.CatalogId)!, existing.Condition) : 0);
            SelectionStats.Children.Add(Label(choice.Item.Kind == BuildingKind.Pantry
                ? $"New storage · {world.Food.Capacity + delta:N0} rations"
                : "After building · " + Forecast(world.Food.Stored, world.Food.Draw - delta), ValidInk));
        }
        if (plot is { } site)
        {
            if (FuelSiteOccupied(city, choice))
                PlacementHint.Text = Text.Error("fuel_site_exists");
            else if (choice.Kind == PlacementKind.Move && site == existing?.Lot)
                PlacementHint.Text = "Choose a different lot.";
            else if (!fits)
                PlacementHint.Text = $"Needs {Text.Quantity(choice.Item.Lots, "clear lot")} starting at lot {site + 1}.";
            else if (!city.Wallet.Covers(price))
                PlacementHint.Text = Text.Missing(city.Wallet, price);
            else
                SelectionStats.Children.Add(IconText("\uE73E", "Fits here", ValidInk));
        }
        else
            PlacementHint.Text = "Choose a destination on the street above.";
        AddAction(verb, async () =>
        {
            if (plot is not { } destination)
                return;
            GameCommand command = choice.Kind switch
            {
                PlacementKind.Blueprint => new PlaceBlueprint(choice.ReferenceId!, 1, destination),
                PlacementKind.Move => new MoveBuilding(choice.ReferenceId!, destination),
                PlacementKind.Upgrade => new UpgradeBuilding(choice.ReferenceId!, choice.Item.Id),
                _ => new PurchaseBuilding(choice.Item.Id, 1, destination)
            };
            if (await Run(command, $"Completed: {choice.Item.Name}."))
            {
                ClearSelectionAction();
                SelectPlot(destination);
            }
        }, price, enabled: !IsDrill && fits && city.Wallet.Covers(price));
        AddAction("Cancel", () =>
        {
            CancelPlotAction();
            return Task.CompletedTask;
        });
    }

    private (int? Plot, bool Fits) PlacementPreview(CitySnapshot city, WorldView world)
    {
        if (placement is not { } choice)
            return (null, false);
        BuildingView? source = selectedPlot is { } selected ? BuildingAt(city, selected) : null;
        int? plot = choice.Kind switch
        {
            PlacementKind.Move => moveDestination,
            PlacementKind.Upgrade => source?.Lot,
            _ => selectedPlot
        };
        if (plot is not { } start)
            return (null, false);
        bool fits = start + choice.Item.Lots <= world.OwnedPlots &&
            !FuelSiteOccupied(city, choice) &&
            (choice.Kind != PlacementKind.Move || start != source?.Lot) &&
            !city.Districts[0].Buildings.Any(building => building.Id != choice.ReferenceId && building.Lot is { } lot &&
                lot < start + choice.Item.Lots && start < lot + building.Lots);
        return (start, fits);
    }

    private static bool FuelSiteOccupied(CitySnapshot city, PlacementChoice choice) =>
        choice.Kind == PlacementKind.Build && WorldRules.Profile(choice.Item.Id) is { FuelProductionPerHour: > 0 } &&
        city.Districts[0].Buildings.Any(building => WorldRules.Profile(building.CatalogId) is { FuelProductionPerHour: > 0 });

    private static Coins PlacementPrice(PlacementChoice choice) => choice.Kind switch
    {
        PlacementKind.Blueprint => WorldRules.BlueprintPrice,
        PlacementKind.Move => new(1),
        _ => choice.Item.Price
    };

    private void ClearSelectionAction()
    {
        choosingUpgrade = false;
        placement = null;
        moveDestination = null;
        removalCandidate = null;
    }

    internal bool CancelPlotAction()
    {
        if (!StreetTab.IsSelected || placement is null && !choosingUpgrade && removalCandidate is null)
            return false;
        bool restoreFocus = IsKeyboardFocusWithin && (Keyboard.FocusedElement is not Button focused || !PlotTiles.Children.Contains(focused));
        PlacementChoice? cancelled = placement;
        ClearSelectionAction();
        if (selectedPlot is { } original)
            RevealPlot(original);
        UpdatePlots();
        PublishStreetSelection();
        if (restoreFocus)
        {
            var source = Management.Visibility == Visibility.Visible ? ManagementCards
                : cancelled?.Kind == PlacementKind.Blueprint ? PlanCards : BuildingCards;
            Button[] choices = source.Children.OfType<Button>().Where(button => button.IsEnabled).ToArray();
            (choices.FirstOrDefault(button => cancelled is not null && Equals(button.Tag, cancelled)) ?? choices.FirstOrDefault())?.Focus();
        }
        return true;
    }

    private void SetSelection(string location, string title, string details, string? catalogId, Condition condition, bool powered, bool locked = false)
    {
        SelectionLocation.Text = location;
        SelectionTitle.Text = title;
        SelectionDetails.Text = details;
        Era era = snapshot?.World?.Era ?? Era.Primitive;
        var key = (era, catalogId, condition, powered, locked);
        if (!portraits.TryGetValue(key, out BitmapSource? portrait))
        {
            const int width = 124;
            const int height = 49;
            const int ground = 41;
            var tile = new PixelCanvas(width, height);
            CityPainter.PaintWorldLandscape(tile, era, ground);
            tile.Fill(0, ground, width, 1, 0xFF728A85);
            tile.Fill(0, ground + 1, width, height - ground - 1, 0xFF2B3A42);
            tile.Fill(45, ground - 1, 38, 1, locked ? 0xFFC18D52 : 0xFFAF9B6C);
            if (catalogId is not null && Text.Item(catalogId) is { } item)
            {
                var shape = new BuildingView(item.Id, item.Id, 0, item.Lots, item.Load, item.Households, condition, powered, null);
                spritePainter.PaintWorldBuilding(tile, shape, (width - CityPainter.EraArtCell) / 2,
                    CityPainter.EraArtCell, ground, powered);
            }
            else
            {
                uint accent = locked ? 0xFFFFD48F : 0xFF93C6A9;
                tile.Fill(width / 2 - 1, ground - 10, 2, 8, accent);
                tile.Fill(width / 2 - 5, ground - 7, 10, 2, accent);
            }
            portrait = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, tile.Pixels, width * 4);
            portrait.Freeze();
            portraits.Add(key, portrait);
        }
        SelectionImage.Source = portrait;
    }

    private void AddAction(string title, Func<Task> action, Coins? price = null, bool enabled = true)
    {
        var button = new Button { Content = title, MinHeight = 40, Margin = new Thickness(0, 0, 0, 4), IsEnabled = enabled };
        if (price is { } cost)
        {
            button.Style = (Style)FindResource("PrimaryButton");
            button.Margin = new Thickness(0, 0, 4, 4);
            button.Padding = new Thickness(8, 5, 8, 5);
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            var content = new DockPanel();
            var amount = CoinRow(cost, highContrast: true);
            DockPanel.SetDock(amount, Dock.Right);
            content.Children.Add(amount);
            content.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
            button.Content = content;
            AutomationProperties.SetName(button, $"{title} · {Text.Price(cost)}");
        }
        button.Click += async (_, _) => await action();
        PropertyButtons.Children.Add(button);
    }

    private void AddBuildingStats(CatalogItem item, Condition condition)
    {
        var (category, icon, ink) = Category(item);
        SelectionStats.Children.Add(IconText(icon, category, ink));
        SelectionStats.Children.Add(IconText("\uF0E2", Text.Quantity(item.Lots, "lot")));
        SelectionStats.Children.Add(IconText("\uE716", Text.Quantity(condition == Condition.Ruined ? 0 : WorldRules.ResidentSlots(item), "resident slot")));
        if (condition != Condition.Ruined && BuildingPerk(item) is { } perk)
            SelectionStats.Children.Add(IconText(icon, perk, ink));
        if (UtilityEffect(item, condition) is { } utility)
            SelectionStats.Children.Add(IconText("\uE7E8", utility, "#FFD48F"));
    }

    private string BuildingEffect(CatalogItem item)
    {
        string slots = Text.Quantity(WorldRules.ResidentSlots(item), "resident slot");
        return string.Join(" · ", new[] { slots, BuildingPerk(item), UtilityEffect(item) }.OfType<string>());
    }

    private string? UtilityEffect(CatalogItem item, Condition condition = Condition.Intact)
    {
        if (snapshot?.World is not { } world)
            return null;
        if (item.Kind == BuildingKind.Farm) return $"Produces {FoodRules.Yield(item, condition):N0} rations/h";
        if (item.Kind == BuildingKind.Pantry) return $"Stores {FoodRules.Yield(item, condition):N0} rations";
        string unit = WorldRules.FuelFor(world.Era)?.Unit ?? "EU";
        if (WorldRules.UtilityProduction(item, world.Era) > 0)
            return $"Supplies {WorldRules.UtilityProduction(item, world.Era, condition):N0} {unit}/h";
        int demand = WorldRules.UtilityDemand(item, world.Era, condition);
        return demand > 0 ? $"Uses {demand:N0} {unit}/h" : null;
    }

    private static string? BuildingPerk(CatalogItem item) => item.Kind switch
        {
            BuildingKind.Army => $"+{item.ServiceLevel} military",
            BuildingKind.Police => $"+{item.ServiceLevel} police",
            _ when WorldRules.Profile(item.Id)?.ShelterCapacity is > 0 and var capacity => $"{capacity} shelter spaces",
            _ => null
    };

    private static string LotRange(int start, int lots) => lots > 1 ? $"Lots {start + 1}–{start + lots}" : $"Lot {start + 1}";

    private Image Sprite(string? id, Condition condition, bool powered, double width, double height, bool locked = false, double opacity = 1)
    {
        var icon = new Image { Source = SpriteSource(id, condition, powered, locked), Width = width, Height = height, Opacity = opacity };
        RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.NearestNeighbor);
        return icon;
    }

    private BitmapSource SpriteSource(string? catalogId, Condition condition, bool powered, bool locked)
    {
        var key = (catalogId, condition, powered, locked);
        if (sprites.TryGetValue(key, out BitmapSource? cached))
            return cached;
        const int width = 40;
        const int height = 32;
        var tile = new PixelCanvas(width, height);
        if (catalogId is not null && Text.Item(catalogId) is { } item)
        {
            var shape = new BuildingView(item.Id, item.Id, 0, item.Lots, item.Load, item.Households, condition, powered, null);
            spritePainter.PaintWorldBuilding(tile, shape, (width - CityPainter.EraArtCell) / 2, CityPainter.EraArtCell, 29, powered);
            tile.Fill(6, 29, width - 12, 1, 0xFF778C89);
        }
        else
        {
            uint ground = locked ? 0xFF867052 : 0xFF669781;
            tile.Fill(6, 24, 28, 4, ground);
            tile.Fill(8, 23, 24, 1, 0xFFBAC8A0);
            if (locked)
            {
                tile.Fill(19, 14, 2, 9, 0xFFBEA178);
                tile.Fill(14, 12, 12, 4, 0xFFCC9A5E);
            }
            else
            {
                tile.Fill(15, 16, 10, 1, 0xFFACCBB6);
                tile.Fill(19, 12, 2, 9, 0xFFACCBB6);
            }
        }
        BitmapSource image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, tile.Pixels, width * sizeof(uint));
        image.Freeze();
        sprites.Add(key, image);
        return image;
    }

    private TextBlock Label(string value, string? color = null, TextAlignment align = TextAlignment.Left, double size = 12) =>
        new() { Text = value, Foreground = Brush(color ?? "#B6C4CA"), FontSize = size, TextWrapping = TextWrapping.Wrap,
            TextAlignment = align };

    private SolidColorBrush Brush(string color)
    {
        if (brushes.TryGetValue(color, out SolidColorBrush? brush))
            return brush;
        brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        brushes.Add(color, brush);
        return brush;
    }
}
