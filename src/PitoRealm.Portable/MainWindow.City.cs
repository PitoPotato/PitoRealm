using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;

namespace PitoRealm.Portable;

internal sealed partial class MainWindow
{
    private int selectedPlot;
    private ComboBox? plotSelector;
    private StackPanel? plotDetail;
    private TextBlock? cityResources;

    private void PickStreetPlot(object? sender, PointerPressedEventArgs args)
    {
        if (city.World is not { } world) return;
        var point = args.GetPosition(Street);
        double scale = Math.Min(Street.Bounds.Width / CityPainter.Width, Street.Bounds.Height / CityPainter.Height);
        if (scale <= 0) return;
        double x = (point.X - (Street.Bounds.Width - CityPainter.Width * scale) / 2) / scale;
        double y = (point.Y - (Street.Bounds.Height - CityPainter.Height * scale) / 2) / scale;
        if (y < 0 || y >= CityPainter.PlotPickingHeight || CityPainter.PlotAt(CityPainter.Width, world, x) is not int plot)
            return;
        Tabs.SelectedIndex = 1;
        if (plotSelector is not null) plotSelector.SelectedIndex = plot;
    }

    private static bool CityLayoutChanged(CitySnapshot? previous, CitySnapshot current)
    {
        if (previous?.World is not { } before || current.World is not { } after) return true;
        DistrictView oldDistrict = previous.Districts[0];
        DistrictView newDistrict = current.Districts[0];
        return previous.Wallet != current.Wallet || before.Era != after.Era || before.OwnedPlots != after.OwnedPlots ||
            before.Population != after.Population || before.ResidentCapacity != after.ResidentCapacity ||
            before.DamagedVehicles != after.DamagedVehicles || before.Food.MaxPacks != after.Food.MaxPacks ||
            before.Advancement?.Ready != after.Advancement?.Ready ||
            before.Food.RecruitLimit(before.Era) != after.Food.RecruitLimit(after.Era) ||
            oldDistrict.Supplies != newDistrict.Supplies || !oldDistrict.Buildings.SequenceEqual(newDistrict.Buildings) ||
            before.Event?.Stage != after.Event?.Stage || before.Event?.Tick != after.Event?.Tick ||
            before.LastEvent?.Id != after.LastEvent?.Id;
    }

    private void RenderCity()
    {
        CityPanel.Children.Clear();
        WorldView world = city.World!;
        DistrictView district = city.Districts[0];
        cityResources = Text("");
        var supplies = Stack(9, default, Text("Resources", "heading"), cityResources,
            Actions(Button($"Utility pack · {Price(WorldRules.UtilityPackPrice)}", () => Run(new BuyUtilityPack(1))),
                Button("Buy food pack · 1 copper", () => Run(new BuyFoodPack(1, world.Era)), enabled: world.Food.MaxPacks > 0),
                Button($"Stock defense · {Price(WorldRules.Kit(world.Era).Price)}", () => Run(new BuySupplies(1)),
                    enabled: district.Supplies < WorldRules.MaximumSupplies)));
        CityPanel.Children.Add(Card(Text($"{WorldRules.For(world.Era).Name} city", "heading"),
            Text($"{world.OwnedPlots}/{world.PlotLimit} plots · {world.Population}/{world.ResidentCapacity} residents")));
        RefreshResources();

        int plotCount = Math.Min(world.PlotLimit, world.OwnedPlots + 1);
        if (plotCount > 0)
        {
            var plots = Enumerable.Range(0, plotCount).Select(plot =>
                $"Plot {plot + 1} · {(plot == world.OwnedPlots ? "Available land" : BuildingAt(plot) is { } item ? CatalogName(item.CatalogId) : "Empty")}")
                .ToArray();
            selectedPlot = Math.Clamp(selectedPlot, 0, plots.Length - 1);
            plotSelector = new ComboBox { ItemsSource = plots, SelectedIndex = selectedPlot, MinWidth = 235 };
            plotDetail = new StackPanel { Spacing = 8 };
            plotSelector.SelectionChanged += (_, _) =>
            {
                if (plotSelector.SelectedIndex < 0) return;
                selectedPlot = plotSelector.SelectedIndex;
                RenderPlot();
            };
            CityPanel.Children.Add(Card(Text("Land & buildings", "heading"), plotSelector, plotDetail));
            RenderPlot();
        }

        CityPanel.Children.Add(Card(supplies));
        string population = world.FreeResidentSlots == 0 ? "Build more housing to make room." :
            $"{world.FreeResidentSlots} free slots · {world.Food.RecruitLimit(world.Era)} residents supported by current food";
        var residents = WorldRules.ResidentKinds.Where(kind => kind.Era <= world.Era)
            .Select(kind => Button($"{kind.Name} · {kind.CopperCost} copper", () => Run(new RecruitResidents(1, kind.Id)),
                enabled: world.FreeResidentSlots > 0 && world.Food.RecruitLimit(world.Era) > 0)).ToArray();
        CityPanel.Children.Add(Card(Text("Residents", "heading"), Text(population), Actions(residents)));

        var amount = Number(1, 1, long.MaxValue);
        CityPanel.Children.Add(Card(Text("Wallet", "heading"), Text(Wallet(city.Wallet)),
            Text("1 gold → 4 silver   ·   1 silver → 3 copper", "muted"),
            Actions(amount, Button("Gold → silver", () => Run(new ConvertCoins(Currency.Gold, Currency.Silver, (long)(amount.Value ?? 1)))),
                Button("Silver → copper", () => Run(new ConvertCoins(Currency.Silver, Currency.Copper, (long)(amount.Value ?? 1)))))));

        if (world.Advancement is { } goal)
        {
            string nextEra = WorldRules.For(world.Era + 1).Name;
            CityPanel.Children.Add(Card(Text($"Advance to {nextEra}", "heading"),
                Text($"Study {goal.StudyMinutes / 60.0:0.#}/{goal.Target.Hours} h · Land {goal.Plots}/{goal.Target.Plots} · " +
                    $"Population {goal.Population}/{goal.Target.Population} · Shelter {goal.Shelter}/{goal.Target.Shelter}"),
                Text($"Local supply {(goal.Demand == 0 ? 100 : 100.0 * goal.Supply / goal.Demand):0}%/{goal.Target.LocalPercent}% · " +
                    $"Reserve {goal.Stored:N0}/{goal.Target.ReserveHours * goal.Draw:N0}"),
                Button($"Advance · {Price(WorldRules.For(world.Era).AdvancePrice)}", () => Run(new AdvanceEra()), gold: true,
                    enabled: goal.Ready && city.Wallet.Covers(WorldRules.For(world.Era).AdvancePrice))));
        }
        RenderGarage(world);
        RenderIncidents(world);
    }

    private void RefreshResources()
    {
        if (cityResources is null || city.World is not { } world) return;
        DistrictView district = city.Districts[0];
        string supply = world.PowerGrid is { } power ? $"Power {power.StoredUnits:N0} units · {power.DrawPerHour:N0} drawn/h" :
            world.FuelReserve is { } fuel ? $"Fuel {fuel.StoredUnits:N0} units · {fuel.DrawPerHour:N0} drawn/h" : "";
        cityResources.Text = $"{supply}\nFood {world.Food.Stored:N0} rations · {world.Food.Demand:0.#} needed/h · " +
            $"{world.Food.Production:N0} produced/h · {district.Supplies} defense packs";
    }

    private BuildingView? BuildingAt(int plot) => city.Districts[0].Buildings.FirstOrDefault(building =>
        building.Lot is int first && plot >= first && plot < first + building.Lots);

    private static string CatalogName(string id) => PitoRealm.Desktop.Text.ItemName(id);

    private void RenderPlot()
    {
        if (plotDetail is null || city.World is not { } world) return;
        plotDetail.Children.Clear();
        int plot = selectedPlot;
        if (plot == world.OwnedPlots)
        {
            plotDetail.Children.Add(Button($"Buy plot {plot + 1} · {Price(world.NextPlotPrice)}",
                () => Run(new BuyLand(plot)), gold: true, enabled: city.Wallet.Covers(world.NextPlotPrice)));
            return;
        }

        if (BuildingAt(plot) is { } built)
        {
            plotDetail.Children.Add(Text($"{CatalogName(built.CatalogId)} · {built.Condition} · " +
                $"{(built.Operational ? "Operating" : "Offline")}"));
            var move = Number((built.Lot ?? 0) + 1, 1, world.OwnedPlots);
            plotDetail.Children.Add(Actions(move,
                Button("Move to plot · 1 copper", () => Run(new MoveBuilding(built.Id, (int)(move.Value ?? 1) - 1))),
                Button($"Repair · {Price(WorldRules.RepairPrice(built.Condition))}", () => Run(new RepairBuilding(built.Id)),
                    enabled: built.Condition != Condition.Intact),
                Button("Demolish…", async () =>
                {
                    if (await Confirm("Demolish building?", $"{CatalogName(built.CatalogId)} will be removed from your city.", "Demolish"))
                        Run(new DemolishBuilding(built.Id));
                })));
            var upgrades = WorldRules.Catalog.Where(item => WorldRules.IsUpgrade(built.CatalogId, item, world.Era))
                .Select(item => Button($"Upgrade to {item.Building.Name} · {Price(item.Building.Price)}",
                    () => Run(new UpgradeBuilding(built.Id, item.Building.Id)),
                    enabled: built.EntitlementId is null && built.Condition != Condition.Ruined)).ToArray();
            if (upgrades.Length > 0) plotDetail.Children.Add(Actions(upgrades));
            return;
        }

        var catalog = WorldRules.Catalog.Where(item => item.Era <= world.Era && item.Building.Purchasable)
            .OrderByDescending(item => item.Era)
            .Select(item => new Option(item.Building.Id,
                $"{item.Building.Name} · {item.Building.Lots} plot(s) · {Price(item.Building.Price)}"))
            .ToArray();
        ComboBox choices = Select("Choose a building", catalog);
        plotDetail.Children.Add(Actions(choices, Button("Build", () =>
        {
            if (SelectedId(choices) is { } id) Run(new PurchaseBuilding(id, 1, plot));
        }, gold: true)));
        foreach (BlueprintView blueprint in city.Blueprints.Where(item => item.PlacedBuildingId is null))
            plotDetail.Children.Add(Button($"Place {CatalogName(blueprint.CatalogId)} blueprint · {Price(WorldRules.BlueprintPrice)}",
                () => Run(new PlaceBlueprint(blueprint.Id, 1, plot))));
    }

    private void RenderGarage(WorldView world)
    {
        var panel = Stack(8, default, Text("Garage", "heading"));
        foreach (VehicleModel model in GarageRules.Models.Where(model => model.Era <= world.Era))
        {
            OwnedVehicle? owned = world.Garage.Vehicles.FirstOrDefault(vehicle => vehicle.ModelId == model.Id);
            if (owned is null)
            {
                panel.Children.Add(Button($"Buy {model.Name} · {model.CopperCost} copper", () => Run(new PurchaseVehicle(model.Id))));
                continue;
            }

            bool displayed = world.Garage.DisplayOrder.Contains(model.Id);
            var color = Number(owned.PaletteId + 1, 1, 3);
            var display = Button(displayed ? "Remove from road" : "Show on road", () =>
            {
                string[] ids = displayed ? world.Garage.DisplayOrder.Where(id => id != model.Id).ToArray() :
                    [.. world.Garage.DisplayOrder, model.Id];
                Run(new SetVehicleDisplay(ids));
            }, enabled: displayed || world.Garage.DisplayOrder.Count < WorldRules.RoadVehicles);
            panel.Children.Add(Actions(Text(model.Name), display, Text("Paint"), color, Button("Apply",
                () => Run(new ConfigureVehicle(model.Id, (int)(color.Value ?? 1) - 1, owned.Mode, owned.PreferredResidentId)))));
        }
        if (world.DamagedVehicles > 0)
            panel.Children.Add(Button($"Repair public vehicle · {world.DamagedVehicles} damaged", () => Run(new RepairVehicle())));
        CityPanel.Children.Add(Card(panel));
    }

    private void RenderIncidents(WorldView world)
    {
        var panel = Stack(8, default, Text("Incidents", "heading"));
        if (world.Event is { } incident)
            panel.Children.Add(Text($"{incident.Name} · {incident.Stage} · {incident.BuildingsHit} buildings hit"));
        else if (world.LastEvent is { } last)
            panel.Children.Add(Text($"Last incident: {last.Name} · {last.BuildingsHit} buildings hit · {last.CivilianLosses} residents lost"));
        else
            panel.Children.Add(Text("No active incident.", "muted"));

        if (world.Event?.Drill == true)
            panel.Children.Add(Button("End drill", () => Run(new EndWorldDrill())));
        else if (launch.Engine.EnableDrills && world.Event is null)
        {
            var choices = Select("Choose a drill", WorldRules.Events.Where(item => item.Era == world.Era)
                .Select(item => new Option(item.Id, item.Name)));
            panel.Children.Add(Actions(choices, Button("Run drill", () =>
            {
                if (SelectedId(choices) is { } id) Run(new StartWorldDrill(id));
            })));
        }
        CityPanel.Children.Add(Card(panel));
    }
}
