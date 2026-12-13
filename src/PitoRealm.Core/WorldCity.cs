using System.Collections.ObjectModel;

namespace PitoRealm.Core;

internal static class WorldCity
{
    public static void Upgrade(ChangeSet changes, DateTimeOffset now)
    {
        GameState state = changes.State;
        DistrictData[] areas = state.Districts.OrderBy(district => district.Id).ToArray();
        BuildingData[] investments = areas.SelectMany(district => district.Buildings)
            .Where(building => building.Item.Purchasable).ToArray();
        var city = new DistrictData { Id = 1 };
        var world = new WorldData();

        if (investments.Length > 0)
        {
            foreach (DistrictData area in areas)
            {
                foreach (BuildingData building in area.Buildings.Where(building => building.Lot.HasValue))
                {
                    building.Lot += (area.Id - 1) * Rules.MaximumLots;
                    city.Buildings.Add(building);
                }
            }
            int lot = city.Buildings.Max(building => building.Lot + WorldRules.Footprint(building.Item)) ?? 0;
            foreach (BuildingData facility in areas.SelectMany(area => area.Buildings).Where(building => !building.Lot.HasValue))
            {
                facility.Lot = lot++;
                city.Buildings.Add(facility);
            }

            world.OwnedPlots = lot;
            world.Era = investments.Any(building => building.CatalogId.StartsWith("tower_", StringComparison.Ordinal) ||
                building.CatalogId == "landmark_dawn") || lot > WorldRules.For(Era.Industrial).PlotLimit
                ? Era.Modern : Era.Industrial;
            long reserve = areas.Max(area => area.ReserveAt(now));
            city.ReserveUntil = now.AddTicks(reserve);
            world.DefenseKits[world.Era] = Math.Min(WorldRules.MaximumSupplies, areas.Sum(area => area.Supplies));
            city.OutageSince = reserve == 0 ? now : null;
            if (state.Pending is { } pending)
            {
                Severity severity = pending.Threat >= 5 ? Severity.Critical : pending.Threat >= 3 ? Severity.Major : Severity.Minor;
                string rule = WorldRules.Events.First(eventRule =>
                    eventRule.Era == world.Era && eventRule.Severity == severity && eventRule.Kind == WorldEventKind.Raid).Id;
                world.Event = new() { RuleId = rule, WarnedAt = pending.WarnedAt, StartsAt = pending.ResolvesAt };
            }
        }
        WorldUtilities.ConvertTimedReserve(world, city, now);
        AddResidents(world, ExistingPopulation(city, world), WorldRules.StandardResident(world.Era));
        state.RulesVersion = WorldRules.Version;
        state.Districts = [city];
        state.World = world;
        state.Pending = null;
        state.SimulatedUntil = now;
        state.NextNotice = world.Population > 0 ? now.AddDays(7) : null;
        changes.Record("world_upgraded", now, new { world.Era, world.OwnedPlots });
    }

    public static void MigratePopulation(ChangeSet changes)
    {
        GameState state = changes.State;
        WorldData world = state.World!;
        int population = state.RulesVersion == WorldRules.PopulationCountVersion
            ? world.LegacyPopulation ?? 0 : ExistingPopulation(City(state), world);
        ResidentKind kind = WorldRules.StandardResident(world.Era);
        AddResidents(world, population, kind);
        world.LegacyPopulation = null;
        // Older active incidents assigned their street actors independently of the population.
        if (world.Event is { Started: true } episode)
        {
            var actors = episode.Units.Where(unit => unit.Health > 0 &&
                unit.Kind is WorldUnitKind.Civilian or WorldUnitKind.Rioter);
            foreach (var (actor, resident) in actors.Zip(world.Residents))
            {
                actor.ResidentId = resident.Id;
                actor.ResidentKindId = kind.Id;
            }
        }
        changes.Dirty = true;
    }

    public static void MigrateUtilities(ChangeSet changes)
    {
        GameState state = changes.State;
        WorldData world = state.World!;
        if (state.RulesVersion <= WorldRules.TimedUtilityVersion || state.RulesVersion == 5 && world.Era < Era.Industrial)
            WorldUtilities.ConvertTimedReserve(world, City(state), state.SimulatedUntil, legacy: true);
        changes.Dirty = true;
    }

    private static void AddResidents(WorldData world, int count, ResidentKind kind)
    {
        for (int i = 0; i < count; i++)
            world.Residents.Add(new(world.NextResidentId++, kind.Id));
    }

    public static DistrictData City(GameState state) => state.Districts[0];

    public static bool HasPower(DistrictData city, WorldData world, DateTimeOffset at)
    {
        UtilityFlow flow = WorldUtilities.Flow(city, world.Era, world.LegacyUtilities);
        return HasUtilities(world, flow, WorldUtilities.Deadline(world, flow), at);
    }

    private static bool HasUtilities(WorldData world, UtilityFlow flow, DateTimeOffset? deadline, DateTimeOffset at) =>
        !world.DrillUtilitiesCut && (flow.Draw == 0 || deadline > at);

    private static int ExistingPopulation(DistrictData city, WorldData world) =>
        Math.Max(0, city.Buildings.Where(building => building.Condition != Condition.Ruined)
            .Sum(building => building.Item.Households) - world.CivilianLosses);

    public static int ResidentCapacity(DistrictData city) => city.Buildings
        .Where(building => building.Condition != Condition.Ruined)
        .Sum(building => WorldRules.ResidentSlots(building.Item));

    public static int Center(BuildingData building) =>
        (building.Lot ?? 0) * WorldRules.UnitsPerPlot + WorldRules.Footprint(building.Item) * WorldRules.UnitsPerPlot / 2;

    public static WorldResidentView[] Residents(DistrictData city, WorldData world)
    {
        int count = Math.Min(WorldRules.VisibleResidents, world.Population);
        if (count == 0)
            return [];
        BuildingData[] sites = city.Buildings.Where(building => building.Condition != Condition.Ruined)
            .OrderByDescending(building => building.IsHome).ThenBy(building => building.Lot)
            .SelectMany(building => Enumerable.Repeat(building, WorldRules.ResidentSlots(building.Item))).ToArray();
        // Give every recruited type a presence on the street even in a crowded city.
        var represented = new HashSet<string>(StringComparer.Ordinal);
        ResidentData[] walkers = world.Population <= count ? world.Residents.ToArray() :
            world.Residents.Where(person => represented.Add(person.KindId))
                .Concat(world.Residents).DistinctBy(person => person.Id).Take(count).OrderBy(person => person.Id).ToArray();
        int right = Math.Max(1, world.OwnedPlots * WorldRules.UnitsPerPlot - 1);
        var residents = new WorldResidentView[count];
        for (int i = 0; i < count; i++)
        {
            ResidentData person = walkers[i];
            BuildingData? site = sites.Length == 0 ? null : sites[i * sites.Length / count];
            int center = site is null ? (i + 1) * right / (count + 1) : Center(site);
            int radius = 140 + person.Id * 77 % 240;
            residents[i] = new(person.Id, site?.Id, Math.Max(0, center - radius), Math.Min(right, center + radius),
                25 + person.Id % 4 * 5, person.Id * 7) { KindId = person.KindId };
        }
        for (int i = 0; i + 1 < count; i += 2)
        {
            WorldResidentView first = residents[i], second = residents[i + 1];
            int left = Math.Max(first.Left, second.Left);
            int end = Math.Min(first.Right, second.Right);
            if (end - left < 90)
                continue;
            int middle = (left + end) / 2;
            int phase = first.Id * 5 % 18;
            residents[i] = first with { Meeting = middle, MeetingSide = -1, MeetingPhase = phase };
            residents[i + 1] = second with { Meeting = middle, MeetingSide = 1, MeetingPhase = phase };
        }
        return residents;
    }

    public static int Defense(BuildingData building, bool power) => building.Condition switch
    {
        Condition.Ruined => 0,
        Condition.Critical => 0,
        Condition.Severe => Math.Max(0, building.Item.ServiceLevel - 2 - (power ? 0 : 1)),
        _ => Rules.ProtectionPoints(building.Item.ServiceLevel, building.Condition, power)
    };

    public static WorldUnitKind DefenseUnit(BuildingData building) => WorldRules.Profile(building.CatalogId)?.Defender
        ?? (building.Item.Kind == BuildingKind.Police ? WorldUnitKind.PoliceCar
            : building.CatalogId == "guard_barracks" ? WorldUnitKind.Helicopter : WorldUnitKind.Gunner);

    private static bool CountsFor(string actual, string requirement) => actual == requirement || requirement switch
    {
        "modern_tower" => actual.StartsWith("tower_", StringComparison.Ordinal),
        "modern_grid" => actual is "utility_grid_upgrade" or "utility_substation",
        "modern_command" => actual == "guard_barracks",
        "industrial_row" => actual is "home_rowhouses" or "home_old_midrise",
        "industrial_plant" => actual is "utility_grid_upgrade" or "utility_substation",
        "industrial_barracks" => actual is "guard_outpost" or "guard_barracks",
        _ => false
    };

    public static IReadOnlyList<EraRequirementView> Requirements(DistrictData city, Era era, bool includeDamaged = false) =>
        Array.AsReadOnly(WorldRules.For(era).Requirements.Select(requirement => new EraRequirementView(requirement.CatalogId,
            city.Buildings.Count(building => (includeDamaged || building.Condition == Condition.Intact) &&
                CountsFor(building.CatalogId, requirement.CatalogId)),
            requirement.Count)).ToArray());

    public static CommandResult Execute(ChangeSet changes, GameCommand command, DateTimeOffset at)
    {
        GameState state = changes.State;
        WorldData world = state.World!;
        DistrictData city = City(state);
        WorldUtilities.Account(world, city, at);
        CommandResult result = Execute(changes, command, at, city, world);
        if (result.Success)
            Simulation.Advance(changes, at);
        return result;
    }

    private static CommandResult Execute(ChangeSet changes, GameCommand command, DateTimeOffset at, DistrictData city, WorldData world)
    {
        GameState state = changes.State;
        switch (command)
        {
            case BuyFoodPack order:
                return WorldFood.Buy(changes, order, at);
            case PurchaseVehicle or ConfigureVehicle or SetVehicleDisplay:
                return GarageRules.Execute(changes, command, at);
            case BuyLand land:
                if (land.Plot != world.OwnedPlots || land.Plot >= WorldRules.For(world.Era).PlotLimit)
                    return CommandResult.Error("plot_unavailable");
                Coins cost = WorldRules.LandPrice(land.Plot);
                if (!state.Wallet.Covers(cost))
                    return CommandResult.Error("insufficient_coins");
                world.OwnedPlots++;
                changes.Record("land_bought", at, new { land.Plot }, default(Coins) - cost);
                return CommandResult.Ok();

            case AdvanceEra:
                EraRule era = WorldRules.For(world.Era);
                if (world.Era == Era.Future)
                    return CommandResult.Error("final_era");
                if (Requirements(city, world.Era).Any(requirement => requirement.Built < requirement.Required))
                    return CommandResult.Error("era_requirements");
                if (CityGoals.View(state, at) is not { Ready: true })
                    return CommandResult.Error("era_progress");
                if (!state.Wallet.Covers(era.AdvancePrice))
                    return CommandResult.Error("insufficient_coins");
                WorldUtilities.AdvanceEra(world, world.Era + 1);
                changes.Record("era_advanced", at, new { world.Era }, default(Coins) - era.AdvancePrice);
                return CommandResult.Ok();

            case RecruitResidents recruit:
                return Recruit(changes, city, world, recruit, at);
            case PurchaseBuilding purchase when purchase.DistrictId == 1:
                return Purchase(changes, city, world, purchase.CatalogId, purchase.Lot, at);
            case UpgradeBuilding upgrade:
                return Upgrade(changes, city, world, upgrade, at);
            case PlaceBlueprint place when place.DistrictId == 1:
                BlueprintData? plan = state.Blueprints.Find(blueprint => blueprint.Id == place.EntitlementId);
                if (plan is null || plan.PlacedBuildingId is not null)
                    return CommandResult.Error(plan is null ? "blueprint_not_found" : "blueprint_already_placed");
                return Purchase(changes, city, world, plan.CatalogId, place.Lot, at, plan);
            case MoveBuilding move:
                BuildingData? moving = city.Buildings.Find(building => building.Id == move.BuildingId);
                if (moving is null)
                    return CommandResult.Error("building_not_found");
                if (moving.Lot == move.Lot)
                    return CommandResult.Error("same_lot");
                if (Placement(city, world, moving.Item, move.Lot, moving) is { } error)
                    return CommandResult.Error(error);
                if (!state.Wallet.Covers(new(1)))
                    return CommandResult.Error("insufficient_coins");
                moving.Lot = move.Lot;
                changes.Record("building_moved", at, new { move.BuildingId, move.Lot }, new(-1));
                return CommandResult.Ok();
            case DemolishBuilding demolish:
                BuildingData? removing = city.Buildings.Find(building => building.Id == demolish.BuildingId);
                if (removing is null)
                    return CommandResult.Error("building_not_found");
                if (removing.Item.Kind == BuildingKind.Pantry)
                {
                    FoodView food = WorldFood.View(city, world);
                    if (food.Stored > food.Capacity + food.Pack - FoodRules.Yield(removing.Item, removing.Condition))
                        return CommandResult.Error("food_storage_limit");
                }
                city.Buildings.Remove(removing);
                if (state.Blueprints.Find(blueprint => blueprint.Id == removing.EntitlementId) is { } detached)
                    detached.PlacedBuildingId = null;
                changes.Record("building_demolished", at, new { demolish.BuildingId });
                return CommandResult.Ok();
            case RepairBuilding repair:
                BuildingData? repairing = city.Buildings.Find(building => building.Id == repair.BuildingId);
                if (repairing is null)
                    return CommandResult.Error("building_not_found");
                if (repairing.Condition == Condition.Intact)
                    return CommandResult.Error("repair_not_needed");
                Coins price = WorldRules.RepairPrice(repairing.Condition);
                if (!state.Wallet.Covers(price))
                    return CommandResult.Error("insufficient_coins");
                repairing.Condition = WorldRules.Repair(repairing.Condition);
                changes.Record("building_repaired", at, new { repair.BuildingId, repairing.Condition }, default(Coins) - price);
                return CommandResult.Ok();
            case BuyUtilityPack { DistrictId: 1 }:
                return AddPack(changes, at, false);
            case RepairVehicle:
                if (world.DamagedVehicles == 0)
                    return CommandResult.Error("repair_not_needed");
                if (!state.Wallet.Covers(new(1)))
                    return CommandResult.Error("insufficient_coins");
                world.DamagedVehicles--;
                if (world.Event?.Units.FirstOrDefault(unit => unit.Team == WorldTeam.Road && unit.Health == 0) is { } car)
                {
                    car.Health = 1;
                    car.Action = WorldUnitAction.Stopped;
                }
                changes.Record("vehicle_repaired", at, new { world.DamagedVehicles }, new(-1));
                return CommandResult.Ok();
            case BuySupplies { DistrictId: 1 } supplies:
                int stocked = world.DefenseKits.GetValueOrDefault(world.Era);
                if (supplies.Quantity <= 0 || supplies.Quantity > WorldRules.MaximumSupplies - stocked)
                    return CommandResult.Error("supply_limit");
                Coins kit = WorldRules.Kit(world.Era).Price;
                Coins kitPrice = new(kit.Copper * supplies.Quantity, kit.Silver * supplies.Quantity, kit.Gold * supplies.Quantity);
                if (!state.Wallet.Covers(kitPrice))
                    return CommandResult.Error("insufficient_coins");
                world.DefenseKits[world.Era] = stocked + supplies.Quantity;
                changes.Record("supplies_bought", at, new { supplies.Quantity, world.Era }, default(Coins) - kitPrice);
                return CommandResult.Ok();
            default:
                return CommandResult.Error("world_command_unavailable");
        }
    }

    private static CommandResult Recruit(ChangeSet changes, DistrictData city, WorldData world, RecruitResidents command, DateTimeOffset at)
    {
        int quantity = command.Quantity;
        if (quantity <= 0)
            return CommandResult.Error("invalid_amount");
        ResidentKind? kind = command.ResidentKindId is null ? WorldRules.StandardResident(world.Era)
            : WorldRules.ResidentKinds.FirstOrDefault(entry => entry.Id == command.ResidentKindId);
        if (kind is null || kind.Era > world.Era)
            return CommandResult.Error("resident_kind_unavailable");
        if (quantity > ResidentCapacity(city) - world.Population)
            return CommandResult.Error("resident_capacity");
        Coins cost = new(quantity * kind.CopperCost);
        if (!changes.State.Wallet.Covers(cost))
            return CommandResult.Error("insufficient_coins");

        var food = WorldFood.View(city, world);
        if (food.RecruitLimit(kind.Era) < quantity) return CommandResult.Error("food_required");
        WorldFood.FirstRecruit(world, food);
        int firstId = world.NextResidentId;
        AddResidents(world, quantity, kind);
        WorldSimulation.WelcomeResidents(city, world, firstId, at);
        changes.Record("residents_recruited", at, new { quantity, world.Population, residentKindId = kind.Id, food.Gift }, default(Coins) - cost);
        return CommandResult.Ok();
    }

    private static string? Placement(DistrictData city, WorldData world, CatalogItem item, int? requested, BuildingData? moving = null)
    {
        int count = WorldRules.Footprint(item);
        if (requested is not int lot || lot < 0 || lot > world.OwnedPlots - count)
            return "plot_not_owned";
        if (city.Buildings.Any(building => building != moving && building.Lot is int start &&
            start < lot + count && lot < start + WorldRules.Footprint(building.Item)))
            return "lot_occupied";
        return null;
    }

    private static CommandResult Upgrade(ChangeSet changes, DistrictData city, WorldData world, UpgradeBuilding upgrade,
        DateTimeOffset at)
    {
        BuildingData? building = city.Buildings.Find(existing => existing.Id == upgrade.BuildingId);
        if (building is null)
            return CommandResult.Error("building_not_found");
        WorldCatalogItem? target = WorldRules.Profile(upgrade.CatalogId);
        if (target is null || building.EntitlementId is not null || building.Condition == Condition.Ruined ||
            !WorldRules.IsUpgrade(building.CatalogId, target, world.Era))
            return CommandResult.Error("upgrade_unavailable");
        CatalogItem item = target.Building;
        if (Placement(city, world, item, building.Lot, building) is { } error)
            return CommandResult.Error(error);
        if (!changes.State.Wallet.Covers(item.Price))
            return CommandResult.Error("insufficient_coins");

        string previousCatalogId = building.CatalogId;
        building.CatalogId = item.Id;
        changes.Record("building_upgraded", at, new { buildingId = building.Id, previousCatalogId, catalogId = item.Id },
            default(Coins) - item.Price);
        return CommandResult.Ok(building.Id);
    }

    private static CommandResult Purchase(ChangeSet changes, DistrictData city, WorldData world, string id,
        int? lot, DateTimeOffset at, BlueprintData? plan = null)
    {
        GameState state = changes.State;
        WorldCatalogItem? profile = WorldRules.Profile(id);
        CatalogItem? item = profile?.Building ?? (plan is not null ? Rules.Items.GetValueOrDefault(id) : null);
        if (item is null)
            return CommandResult.Error("item_not_for_sale");
        if (profile is not null && profile.Era > world.Era)
            return CommandResult.Error("era_locked");
        if (profile is { FuelProductionPerHour: > 0 } && city.Buildings.Any(building =>
                WorldRules.Profile(building.CatalogId) is { FuelProductionPerHour: > 0 }))
            return CommandResult.Error("fuel_site_exists");
        if (Placement(city, world, item, lot) is { } error)
            return CommandResult.Error(error);
        Coins price = plan is null ? item.Price : WorldRules.BlueprintPrice;
        if (!state.Wallet.Covers(price))
            return CommandResult.Error("insufficient_coins");
        long order = state.NextBuilding++;
        var building = new BuildingData
        {
            Id = FormattableString.Invariant($"b{order:D12}"), Lot = lot, Order = order, CatalogId = item.Id,
            EntitlementId = plan?.Id
        };
        if (plan is not null)
            plan.PlacedBuildingId = building.Id;
        city.Buildings.Add(building);
        if (building.IsHome && !state.StarterGrantUsed)
        {
            world.UtilityUnitTicks = Math.Max(world.UtilityUnitTicks, WorldUtilities.Pack(world.Era));
            state.StarterGrantUsed = true;
        }
        changes.Record(plan is null ? "building_bought" : "blueprint_rebuilt", at,
            new { buildingId = building.Id, catalogId = item.Id, lot }, default(Coins) - price);
        return CommandResult.Ok(building.Id);
    }

    public static CommandResult AddPack(ChangeSet changes, DateTimeOffset at, bool automatic)
    {
        DistrictData city = City(changes.State);
        WorldData world = changes.State.World!;
        if (world.Population == 0 && (automatic || ResidentCapacity(city) == 0))
            return CommandResult.Error("first_home_required");
        UtilityFlow flow = WorldUtilities.Flow(city, world.Era, world.LegacyUtilities);
        long reserve = WorldUtilities.StockAt(world, flow, at);
        if (automatic && (flow.Draw == 0 || reserve > Rules.LowReserve.Ticks * flow.Draw))
            return CommandResult.Error("reserve_sufficient");
        long pack = WorldUtilities.Pack(world.Era);
        if (reserve > pack * (WorldRules.UtilityStoragePacks - 1))
            return CommandResult.Error("reserve_limit");
        if (!changes.State.Wallet.Covers(WorldRules.UtilityPackPrice))
            return CommandResult.Error("insufficient_coins");
        world.UtilityUnitTicks = reserve + pack;
        world.UtilityAccountedAt = at;
        if (WorldRules.FuelFor(world.Era) is { } fuel)
            changes.Record("utility_pack", at, new { automatic, fuel = fuel.Name, fuelUnits = fuel.PackUnits }, default(Coins) - WorldRules.UtilityPackPrice);
        else
            changes.Record("utility_pack", at, new { automatic, energyUnits = WorldRules.EnergyPackUnits }, default(Coins) - WorldRules.UtilityPackPrice);
        return CommandResult.Ok();
    }

    public static (DistrictView District, WorldView World) View(GameState state, DateTimeOffset now, CitySnapshot? previous = null)
    {
        WorldData world = state.World!;
        DistrictData city = City(state);
        bool electric = world.Era >= Era.Industrial;
        UtilityFlow flow = WorldUtilities.Flow(city, world.Era, world.LegacyUtilities);
        DateTimeOffset? deadline = WorldUtilities.Deadline(world, flow);
        decimal stock = WorldUtilities.StockAt(world, flow, now) / (decimal)TimeSpan.TicksPerHour;
        PowerGridView? grid = electric ? new(stock, flow.Demand, flow.AvailableProduction, flow.LocalSupply) : null;
        FuelReserveView? fuel = electric ? null : new(stock, flow.Demand, flow.AvailableProduction, flow.LocalSupply);
        long reserve = Math.Max(0, ((deadline ?? now) - now).Ticks);
        bool power = HasUtilities(world, flow, deadline, now);
        bool lowReserve = world.Population > 0 && (flow.Draw > 0 || !power) && reserve <= Rules.LowReserve.Ticks;
        if (previous is { World: { Event: null } oldWorld } && world.Event is null &&
            previous.HistoryVersion == state.HistoryVersion)
        {
            DistrictView oldDistrict = previous.Districts[0];
            if (oldDistrict.HasPower == power && oldDistrict.ReserveUntil == deadline)
            {
                return (oldDistrict with { ReserveMilliseconds = reserve / TimeSpan.TicksPerMillisecond, LowReserve = lowReserve },
                    oldWorld with
                    {
                        ObservedAt = now, PowerGrid = grid, FuelReserve = fuel,
                        NoticeStudyMinutesRemaining = Math.Max(0, world.NoticeAfterMinutes - state.CompletedMinutes),
                        Food = WorldFood.View(city, world), Advancement = CityGoals.View(state, now),
                        LastEvent = oldWorld.LastEvent is { } last ? last with { ObservedAt = now } : null
                    });
            }
        }

        int population = world.Population;
        DateTimeOffset? unrest = city.OutageSince is { } outage ? outage + WorldRules.OutageToRiot : null;
        if (unrest is { } nextRiot && world.RiotAllowedAt is { } allowed &&
            allowed + (WorldRules.OutageToRiot - WorldRules.OutageWarning) > nextRiot)
            unrest = allowed + (WorldRules.OutageToRiot - WorldRules.OutageWarning);
        var buildings = Array.AsReadOnly(city.Buildings.OrderBy(building => building.Lot).Select(building =>
        {
            CatalogItem item = building.Item;
            int demand = WorldRules.UtilityDemand(item, world.Era, building.Condition);
            bool operational = WorldRules.UtilityProduction(item, world.Era) > 0
                ? WorldRules.UtilityProduction(item, world.Era, building.Condition) > 0 && !world.DrillUtilitiesCut
                : building.Condition != Condition.Ruined && (demand == 0 || power);
            return new BuildingView(building.Id, building.CatalogId, building.Lot, WorldRules.Footprint(item),
                demand, item.Households, building.Condition, operational, building.EntitlementId);
        }).ToArray());
        int Strength(BuildingKind kind) => city.Buildings.Where(building => building.Item.Kind == kind).Sum(building => Defense(building, power));
        return (new(1, population > 0 ? DistrictStatus.Active : DistrictStatus.Planned, 0, default, world.OwnedPlots,
                flow.Demand, flow.AvailableProduction, flow.AvailableProduction, population, power, power, reserve / TimeSpan.TicksPerMillisecond,
                deadline, city.OutageSince, lowReserve,
                world.DefenseKits.GetValueOrDefault(world.Era), Strength(BuildingKind.Police), Strength(BuildingKind.Army), buildings),
            new(world.Era, world.OwnedPlots, WorldRules.For(world.Era).PlotLimit, population, world.CivilianLosses,
                world.DamagedVehicles, WorldRules.LandPrice(world.OwnedPlots), Requirements(city, world.Era),
                unrest,
                world.Event?.View(now), world.LastEvent?.View(now), now, Array.AsReadOnly(Residents(city, world)))
            {
                PowerGrid = grid,
                NoticeStudyMinutesRemaining = Math.Max(0, world.NoticeAfterMinutes - state.CompletedMinutes),
                Food = WorldFood.View(city, world), Garage = GarageRules.View(world), Advancement = CityGoals.View(state, now),
                FuelReserve = fuel,
                ResidentCapacity = ResidentCapacity(city),
                ResidentCounts = new ReadOnlyDictionary<string, int>(world.Residents.GroupBy(resident => resident.KindId)
                    .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal))
            });
    }
}
