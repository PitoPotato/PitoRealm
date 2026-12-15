namespace PitoRealm.Core;

public enum Era { Primitive, Stone, Bronze, Medieval, Industrial, Modern, Future }
public enum BuildingArt { Shelter, House, Hall, Store, Power, Fortress, Workshop, Tower, Landmark, ShelterBunker, Farm, Pantry }
public enum WorldUnitKind { Civilian, Rioter, Wildlife, Mammoth, Raider, Automaton, Robot, Scout, Sentinel, Guard, Gunner, Patrol, Drone, Vehicle, Alien, ArmedCrew, SteamEngine, SiegeRam, PoliceCar, Helicopter }
public enum WorldUnitAction { Moving, Fleeing, Sheltered, Attacking, Stopped, Disabled, Protesting, Deploying }
public enum WorldEventKind { Raid, Riot }
public enum WorldEventStage { Warning, Active, Resolved }
public enum Severity { Minor, Major, Critical }

public sealed record EraRequirement(string CatalogId, int Count = 1);
public sealed record DefenseKit(string Name, Coins Price, int Bonus);
public sealed record EraRule(Era Era, string Name, int PlotLimit, Coins AdvancePrice,
    IReadOnlyList<EraRequirement> Requirements);
public sealed record WorldCatalogItem(Era Era, CatalogItem Building, BuildingArt Art,
    WorldUnitKind? Defender = null, int ShelterCapacity = 0, int EnergyDemandPerHour = 0, int EnergyGenerationPerHour = 0,
    int FuelDemandPerHour = 0, int FuelProductionPerHour = 0);
public sealed record FuelRule(string Name, string Unit, int PackUnits)
{
    public int StorageUnits => PackUnits * WorldRules.UtilityStoragePacks;
}
public sealed record WorldEventTiming(TimeSpan Step, TimeSpan DamageDelay, TimeSpan DamageInterval, TimeSpan Duration);
public sealed record WorldEventRule(string Id, Era Era, string Name, WorldEventKind Kind,
    Severity Severity, TimeSpan Warning, WorldEventTiming Timing, int Units, int Strength, int MaximumBuildings,
    WorldUnitKind Attacker, int MaximumLosses);
public sealed record EraRequirementView(string CatalogId, int Built, int Required);
public sealed record WorldUnitView(int Id, WorldUnitKind Kind, WorldUnitAction Action,
    int Position, int PreviousPosition, int Health, int? TargetPosition, bool Hostile, string? TargetBuildingId = null,
    bool FacingRight = true)
{
    public int? ResidentId { get; init; }
    public string? ResidentKindId { get; init; }
}
public sealed record ResidentKind(string Id, Era Era, string Name, long CopperCost);
public enum ResidentActivity { Walking, Running, Resting, Greeting, Talking }
public readonly record struct ResidentPose(int Position, bool FacingRight, ResidentActivity Activity);
public sealed record WorldResidentView(int Id, string? HomeBuildingId, int Left, int Right, int Speed, int Phase)
{
    public string? KindId { get; init; }
    public int? Meeting { get; init; }
    public int MeetingSide { get; init; }
    public int MeetingPhase { get; init; }

    public (int Position, bool FacingRight) At(DateTimeOffset at)
    {
        ResidentPose pose = PoseAt(at);
        return (pose.Position, pose.FacingRight);
    }

    public ResidentPose PoseAt(DateTimeOffset at)
    {
        double time = at.ToUnixTimeMilliseconds() / 1000.0;
        if (Meeting is { } center)
        {
            double t = Cycle(time + MeetingPhase, 18);
            int chat = center + MeetingSide * 22;
            int start = Math.Clamp(chat + MeetingSide * 125, Left, Right);
            bool towardRight = MeetingSide < 0;
            if (t < 5)
                return new(Interpolate(start, chat, t / 5), towardRight, ResidentActivity.Walking);
            if (t < 10)
                return new(chat, towardRight, t < 6 ? ResidentActivity.Greeting : ResidentActivity.Talking);
            if (t < 13)
                return new(Interpolate(chat, start, (t - 10) / 3), !towardRight, ResidentActivity.Running);
            return new(start, towardRight, ResidentActivity.Resting);
        }

        int distance = Right - Left;
        double walk = Math.Max(1, distance / (double)Speed);
        double run = walk * 0.56;
        double loop = Cycle(time + Phase, walk + run + 4);
        if (loop < walk)
            return new(Interpolate(Left, Right, loop / walk), true, ResidentActivity.Walking);
        if (loop < walk + 2)
            return new(Right, false, ResidentActivity.Resting);
        if (loop < walk + 2 + run)
            return new(Interpolate(Right, Left, (loop - walk - 2) / run), false, ResidentActivity.Running);
        return new(Left, true, ResidentActivity.Resting);

        static double Cycle(double seconds, double duration) => seconds - Math.Floor(seconds / duration) * duration;
        static int Interpolate(int from, int to, double fraction) => from + (int)Math.Round((to - from) * fraction);
    }
}
public sealed record WorldEventView(string Id, string Name, WorldEventKind Kind, Severity Severity,
    WorldEventStage Stage, DateTimeOffset WarnedAt, DateTimeOffset StartsAt, DateTimeOffset? EndsAt,
    bool Drill, int Tick, int CivilianLosses, int BuildingsHit, int VehiclesHit, int EnemiesStopped,
    IReadOnlyList<WorldUnitView> Units, WorldEventTiming Timing, DateTimeOffset ObservedAt,
    DateTimeOffset? NextStepAt, DateTimeOffset FirstDamageAt, DateTimeOffset RetreatAt);
public sealed record WorldView(Era Era, int OwnedPlots, int PlotLimit, int Population, int CivilianLosses,
    int DamagedVehicles, Coins NextPlotPrice, IReadOnlyList<EraRequirementView> Requirements,
    DateTimeOffset? UnrestAt, WorldEventView? Event, WorldEventView? LastEvent, DateTimeOffset ObservedAt,
    IReadOnlyList<WorldResidentView> Residents)
{
    public PowerGridView? PowerGrid { get; init; }
    public FuelReserveView? FuelReserve { get; init; }
    public FoodView Food { get; init; } = null!;
    public GarageView Garage { get; init; } = GarageView.Empty;
    public long NoticeStudyMinutesRemaining { get; init; }
    public AdvancementView? Advancement { get; init; }
    public int ResidentCapacity { get; init; }
    public IReadOnlyDictionary<string, int> ResidentCounts { get; init; } = new Dictionary<string, int>();
    public int FreeResidentSlots => Math.Max(0, ResidentCapacity - Population);
}

public sealed record PowerGridView(decimal StoredUnits, int DemandPerHour, int AvailableGenerationPerHour, int LocalSupplyPerHour)
{
    public int DrawPerHour => DemandPerHour - LocalSupplyPerHour;
}
public sealed record FuelReserveView(decimal StoredUnits, int DemandPerHour, int AvailableProductionPerHour, int LocalSupplyPerHour)
{
    public int DrawPerHour => DemandPerHour - LocalSupplyPerHour;
}

public static class WorldRules
{
    internal const int PopulationlessVersion = 2;
    internal const int PopulationCountVersion = 3;
    internal const int TimedUtilityVersion = 4;
    public const int Version = 7;
    public const int UnitsPerPlot = 100;
    public const long ResidentCopperCost = 1;
    internal const int VisibleResidents = 24;
    public const int MaximumSupplies = 6;
    public const int RoadVehicles = 4;
    public static readonly Coins UtilityPackPrice = new(3);
    public const int UtilityStoragePacks = 4;
    public const int EnergyPackUnits = 2880;
    public const int EnergyStorageUnits = EnergyPackUnits * UtilityStoragePacks;
    public const int LocalBaseLoadPerHour = 40;
    public const int LocalAdditionalLoadPercent = 90;
    private const int LegacyDemandDiscountPerEra = 20;
    private const int LegacyMinimumDemandPercent = 40;
    public static int ResidentSlots(CatalogItem item) => Math.Max(1, item.Households);
    public static IReadOnlyList<ResidentKind> ResidentKinds { get; } = Array.AsReadOnly<ResidentKind>(
    [
        new("camp_gatherer", Era.Primitive, "Camp Gatherer", 1), new("camp_tracker", Era.Primitive, "Camp Tracker", 2),
        new("stone_forager", Era.Stone, "Forager", 1), new("stone_carver", Era.Stone, "Stone Carver", 2),
        new("bronze_farmer", Era.Bronze, "Farmer", 1), new("bronze_smith", Era.Bronze, "Bronzesmith", 2),
        new("medieval_villager", Era.Medieval, "Villager", 1), new("medieval_merchant", Era.Medieval, "Merchant", 2),
        new("industrial_worker", Era.Industrial, "Factory Worker", 1), new("industrial_mechanic", Era.Industrial, "Mechanic", 2),
        new("modern_commuter", Era.Modern, "Commuter", 1), new("modern_medic", Era.Modern, "Medic", 2),
        new("future_colonist", Era.Future, "Colonist", 1), new("future_engineer", Era.Future, "Orbital Engineer", 2)
    ]);
    public static ResidentKind StandardResident(Era era) => ResidentKinds[(int)era * 2];
    public static readonly TimeSpan OutageWarning = TimeSpan.FromMinutes(45);
    public static readonly TimeSpan OutageToRiot = TimeSpan.FromMinutes(90);
    // A drill plays the real event step for step, one second per ten-minute step, so it ends the same way.
    public static WorldEventTiming DrillTiming(WorldEventTiming real)
    {
        TimeSpan Seconds(TimeSpan span) => TimeSpan.FromSeconds(span / real.Step);
        return new(TimeSpan.FromSeconds(1), Seconds(real.DamageDelay), Seconds(real.DamageInterval), Seconds(real.Duration));
    }
    private static readonly WorldEventTiming MinorTiming = SiegeTiming(60, 60, 6);
    private static readonly WorldEventTiming MajorTiming = SiegeTiming(60, 60, 10);
    private static readonly WorldEventTiming CriticalTiming = SiegeTiming(60, 60, 16);
    private static readonly WorldEventTiming RiotTiming = SiegeTiming(30, 40, 8);

    public static IReadOnlyList<EraRule> Eras { get; } = Array.AsReadOnly<EraRule>(
    [
        new(Era.Primitive, "Primitive", 8, new(3), [new("camp_shelter"), new("camp_hearth"), new("camp_watch")]),
        new(Era.Stone, "Stone Age", 14, new(5, 4), [new("stone_home", 2), new("stone_workshop"), new("stone_mammoth")]),
        new(Era.Bronze, "Bronze Age", 21, new(6, 7, 1), [new("bronze_home", 2), new("bronze_foundry"), new("bronze_wall")]),
        new(Era.Medieval, "Medieval", 30, new(6, 12, 2), [new("medieval_home", 2), new("medieval_mill"), new("medieval_keep")]),
        new(Era.Industrial, "Industrial", 42, new(12, 22, 2), [new("industrial_row", 2), new("industrial_plant"), new("industrial_barracks"), new("industrial_shelter")]),
        new(Era.Modern, "Modern", 58, new(15, 30, 5), [new("modern_tower", 2), new("modern_grid"), new("modern_command"), new("modern_shelter")]),
        new(Era.Future, "Future", 72, default, [])
    ]);

    private static readonly FuelRule[] Fuel =
    [
        new("Firewood", "bundles", 720),
        new("Firewood", "bundles", 1440),
        new("Charcoal", "sacks", 2880),
        new("Lamp Oil", "flasks", 3600)
    ];

    private static readonly DefenseKit[] Kits =
    [
        new("Wooden Spear Bundle", new(1), 1), new("Stone Spear Bundle", new(1), 1),
        new("Bronze Shield Crate", new(2), 1), new("Crossbow Crate", new(2), 1),
        new("Ammunition Crate", new(0, 1), 2), new("Patrol Supply Crate", new(0, 1), 2),
        new("Drone Battery Crate", new(0, 2), 3)
    ];

    public static IReadOnlyList<WorldCatalogItem> Catalog { get; } = Array.AsReadOnly<WorldCatalogItem>(
    [
        Item(Era.Primitive, "camp_shelter", "Hide Tent", new(1), BuildingKind.Housing, BuildingArt.Shelter, homes: 2, fuel: 10),
        Item(Era.Primitive, "camp_hearth", "Communal Hearth", new(1), BuildingKind.Power, BuildingArt.Power, fuel: 4),
        Item(Era.Primitive, "camp_watch", "Wooden Watchtower", new(2), BuildingKind.Army, BuildingArt.Fortress, level: 1, unit: WorldUnitKind.Scout, fuel: 1),
        Item(Era.Primitive, "camp_cave", "Shelter Cave", new(2), BuildingKind.Civic, BuildingArt.ShelterBunker, shelter: 4, fuel: 1),
        Item(Era.Primitive, "camp_woodpile", "Wood Gathering Yard", new(2), BuildingKind.Power, BuildingArt.Store, fuelProduction: 12),
        Item(Era.Stone, "stone_home", "Stone House", new(2, 1), BuildingKind.Housing, BuildingArt.House, homes: 3, fuel: 12),
        Item(Era.Stone, "stone_workshop", "Stone Workshop", new(3, 2), BuildingKind.Civic, BuildingArt.Workshop, fuel: 10),
        Item(Era.Stone, "stone_mammoth", "Mammoth Pen", new(3, 3), BuildingKind.Army, BuildingArt.Fortress, lots: 2, level: 3, unit: WorldUnitKind.Mammoth, fuel: 5),
        Item(Era.Stone, "stone_store", "Granary", new(4), BuildingKind.Power, BuildingArt.Store, fuel: 4),
        Item(Era.Stone, "stone_woodcamp", "Woodcutters' Camp", new(3, 1), BuildingKind.Power, BuildingArt.Workshop, fuelProduction: 44),
        Item(Era.Bronze, "bronze_home", "Mudbrick House", new(4, 2), BuildingKind.Housing, BuildingArt.House, homes: 4, load: 1, fuel: 15),
        Item(Era.Bronze, "bronze_foundry", "Bronze Foundry", new(2, 2, 1), BuildingKind.Power, BuildingArt.Workshop, fuel: 24),
        Item(Era.Bronze, "bronze_wall", "Bronze City Gate", new(5, 5), BuildingKind.Army, BuildingArt.Fortress, lots: 2, level: 3, unit: WorldUnitKind.Sentinel, fuel: 8),
        Item(Era.Bronze, "bronze_hall", "Meeting Hall", new(4, 2), BuildingKind.Civic, BuildingArt.Hall, shelter: 7, fuel: 10),
        Item(Era.Bronze, "bronze_charcoal_kiln", "Charcoal Kiln", new(3, 3), BuildingKind.Power, BuildingArt.Workshop, fuelProduction: 90),
        Item(Era.Medieval, "medieval_home", "Timber House", new(6, 4), BuildingKind.Housing, BuildingArt.House, homes: 6, load: 1, fuel: 18),
        Item(Era.Medieval, "medieval_mill", "Watermill", new(9, 7), BuildingKind.Power, BuildingArt.Power, fuel: 14),
        Item(Era.Medieval, "medieval_keep", "Keep", new(5, 5, 1), BuildingKind.Army, BuildingArt.Fortress, lots: 2, level: 4, unit: WorldUnitKind.Guard, fuel: 13),
        Item(Era.Medieval, "medieval_hall", "Refuge Hall", new(5, 4), BuildingKind.Civic, BuildingArt.Hall, shelter: 9, fuel: 11),
        Item(Era.Medieval, "medieval_oil_press", "Lamp Oil Press", new(6, 4), BuildingKind.Power, BuildingArt.Workshop, fuelProduction: 136),
        Item(Era.Industrial, "industrial_row", "Workers' Row Houses", new(6, 5, 1), BuildingKind.Housing, BuildingArt.House, lots: 2, homes: 9, load: 2, demand: 36),
        Item(Era.Industrial, "industrial_plant", "Coal Power Plant", new(5, 10), BuildingKind.Power, BuildingArt.Power, lots: 2, generation: 96),
        Item(Era.Industrial, "industrial_barracks", "Infantry Barracks", new(6, 9, 1), BuildingKind.Army, BuildingArt.Fortress, lots: 2, level: 5, unit: WorldUnitKind.Gunner, demand: 28),
        Item(Era.Industrial, "industrial_shelter", "Shelter Bunker", new(7, 8), BuildingKind.Civic, BuildingArt.ShelterBunker, shelter: 12, demand: 12),
        Item(Era.Modern, "modern_tower", "Residential Tower", new(6, 10, 2), BuildingKind.Housing, BuildingArt.Tower, lots: 2, homes: 16, load: 3, demand: 62),
        Item(Era.Modern, "modern_grid", "Oil and Gas Power Plant", new(9, 16), BuildingKind.Power, BuildingArt.Power, lots: 2, generation: 160),
        Item(Era.Modern, "modern_police", "Police Headquarters", new(4, 4, 2), BuildingKind.Police, BuildingArt.Hall, level: 4, unit: WorldUnitKind.PoliceCar, demand: 25),
        Item(Era.Modern, "modern_command", "Command Center", new(10, 12, 3), BuildingKind.Army, BuildingArt.Fortress, lots: 2, level: 6, unit: WorldUnitKind.Helicopter, demand: 55),
        Item(Era.Modern, "modern_shelter", "Evacuation Center", new(10, 12), BuildingKind.Civic, BuildingArt.ShelterBunker, shelter: 16, demand: 24),
        Item(Era.Future, "future_arcology", "Arcology Tower", new(12, 12, 4), BuildingKind.Housing, BuildingArt.Tower, lots: 3, homes: 26, load: 5, demand: 115),
        Item(Era.Future, "future_reactor", "Nuclear Ring Reactor", new(12, 28), BuildingKind.Power, BuildingArt.Power, lots: 2, generation: 264),
        Item(Era.Future, "future_hangar", "Defense Drone Hangar", new(15, 15, 5), BuildingKind.Army, BuildingArt.Fortress, lots: 2, level: 8, unit: WorldUnitKind.Drone, demand: 92),
        Item(Era.Future, "future_dome", "Shelter Dome", new(10, 12, 1), BuildingKind.Civic, BuildingArt.ShelterBunker, lots: 2, shelter: 24, demand: 44),
        Item(Era.Future, "future_spire", "Horizon Spire", new(30, 24, 12), BuildingKind.Civic, BuildingArt.Landmark, lots: 4, load: 4, demand: 140),
        .. FoodRules.Buildings()
    ]);

    internal static readonly IReadOnlyDictionary<string, WorldCatalogItem> Items =
        Catalog.ToDictionary(item => item.Building.Id, StringComparer.Ordinal);

    public static IReadOnlyList<WorldEventRule> Events { get; } = Array.AsReadOnly(CreateEvents());
    internal static readonly IReadOnlyDictionary<string, WorldEventRule> EventItems =
        Events.ToDictionary(item => item.Id, StringComparer.Ordinal);

    public static EraRule For(Era era) => Eras[(int)era];
    public static FuelRule? FuelFor(Era era) => era < Era.Industrial ? Fuel[(int)era] : null;
    public static int UtilityPackUnits(Era era) => FuelFor(era)?.PackUnits ?? EnergyPackUnits;
    public static DefenseKit Kit(Era era) => Kits[(int)era];
    public static Coins LandPrice(int plot) => new(1 + plot / 8);
    public static Coins RepairPrice(Condition condition) => condition switch
    {
        Condition.Damaged => new(1),
        Condition.Severe => new(1),
        Condition.Critical => new(2),
        Condition.Ruined => new(3),
        _ => default
    };

    public static Condition Damage(Condition current) => current switch
    {
        Condition.Intact => Condition.Damaged,
        Condition.Damaged => Condition.Severe,
        Condition.Severe => Condition.Critical,
        _ => Condition.Ruined
    };

    public static Condition Repair(Condition current) => Condition.Intact;
    public static readonly Coins BlueprintPrice = new(4, 2);

    internal static int Footprint(CatalogItem item) => Math.Max(1, item.Lots);
    public static WorldCatalogItem? Profile(string id) => Items.GetValueOrDefault(id);

    public static int UtilityDemand(CatalogItem item, Era era, Condition condition = Condition.Intact)
    {
        if (condition == Condition.Ruined || item.Kind is BuildingKind.Farm or BuildingKind.Pantry)
            return 0;
        if (Profile(item.Id) is { } profile)
        {
            int demand = era < Era.Industrial ? profile.FuelDemandPerHour : profile.Era >= Era.Industrial
                ? profile.EnergyDemandPerHour : Math.Max(1, (profile.FuelDemandPerHour + 1) / 2);
            int percent = Math.Max(LegacyMinimumDemandPercent,
                100 - Math.Max(0, era - profile.Era) * LegacyDemandDiscountPerEra);
            return (demand * percent + 99) / 100;
        }
        return item.Id switch
        {
            "street_lamps" => 8,
            "basic_water" => 5,
            _ when item.Kind is BuildingKind.Police or BuildingKind.Army => 5 + item.ServiceLevel * 5,
            _ => item.Load * 12
        };
    }

    public static int UtilityProduction(CatalogItem item, Era era, Condition condition = Condition.Intact)
    {
        WorldCatalogItem? profile = Profile(item.Id);
        int output = (era < Era.Industrial ? profile?.FuelProductionPerHour : profile?.EnergyGenerationPerHour) ?? 0;
        return condition switch
        {
            Condition.Intact => output,
            Condition.Damaged => output * 3 / 4,
            Condition.Severe => output / 3,
            _ => 0
        };
    }

    public static bool IsUpgrade(string sourceId, WorldCatalogItem target, Era unlocked) =>
        Profile(sourceId) is { } source && source.Building.Kind == target.Building.Kind &&
        target.Era > source.Era && target.Era <= unlocked &&
        (target.FuelProductionPerHour == 0 || source.FuelProductionPerHour > 0) &&
        (source.FuelProductionPerHour == 0 || target.FuelProductionPerHour > 0 || target.EnergyGenerationPerHour > 0);

    private static WorldEventTiming SiegeTiming(int graceMinutes, int damageIntervalMinutes, int durationHours) =>
        new(TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(graceMinutes), TimeSpan.FromMinutes(damageIntervalMinutes),
            TimeSpan.FromHours(durationHours));

    private static WorldCatalogItem Item(Era era, string id, string name, Coins price, BuildingKind kind,
        BuildingArt art, int lots = 1, int homes = 0, int load = 0, int level = 0,
        WorldUnitKind? unit = null, int shelter = 0, int demand = 0, int generation = 0, int fuel = 0, int fuelProduction = 0) =>
        new(era, new(id, name, price, kind, lots, load, homes, 0, ServiceLevel: level), art, unit, shelter, demand, generation,
            fuel, fuelProduction);

    private static WorldEventRule[] CreateEvents()
    {
        (string Minor, string Major, string Critical, WorldUnitKind Unit, WorldUnitKind Heavy, WorldUnitKind Crisis)[] eras =
        [
            ("Wildlife Near Camp", "Wildlife Stampede", "Camp Overrun", WorldUnitKind.Wildlife, WorldUnitKind.Mammoth, WorldUnitKind.Mammoth),
            ("Hungry Wolf Pack", "Wandering Mammoths", "Mammoth Stampede", WorldUnitKind.Wildlife, WorldUnitKind.Mammoth, WorldUnitKind.Mammoth),
            ("Foundry Raiders", "Gate Raid", "Valley Raid", WorldUnitKind.Raider, WorldUnitKind.Raider, WorldUnitKind.Raider),
            ("Outpost Harassment", "City Raid", "Siege", WorldUnitKind.Raider, WorldUnitKind.Raider, WorldUnitKind.SiegeRam),
            ("Runaway Steam Engine", "Factory Automaton Uprising", "Industrial Automaton Assault", WorldUnitKind.SteamEngine, WorldUnitKind.Automaton, WorldUnitKind.Automaton),
            ("Armed Robbery", "Coordinated Robberies", "Robot Assault", WorldUnitKind.ArmedCrew, WorldUnitKind.ArmedCrew, WorldUnitKind.Robot),
            ("Rogue Drones", "Autonomous Robot Swarm", "Alien Landing", WorldUnitKind.Drone, WorldUnitKind.Robot, WorldUnitKind.Alien)
        ];
        var events = new List<WorldEventRule>();
        for (int index = 0; index < eras.Length; index++)
        {
            var row = eras[index];
            Era era = (Era)index;
            // The first two eras have the weakest defenders, so they face two thirds of the attackers.
            bool early = era <= Era.Stone;
            events.Add(new($"era_{index}_minor", era, row.Minor, WorldEventKind.Raid, Severity.Minor,
                TimeSpan.FromHours(6), MinorTiming, early ? 2 : 3, 1, 2, row.Unit, 1));
            events.Add(new($"era_{index}_major", era, row.Major, WorldEventKind.Raid, Severity.Major,
                TimeSpan.FromHours(12), MajorTiming, early ? 3 : 5, 2, 4, row.Heavy, 2));
            events.Add(new($"era_{index}_critical", era, row.Critical, WorldEventKind.Raid, Severity.Critical,
                TimeSpan.FromHours(24), CriticalTiming, early ? 5 : 8, 3, 8, row.Crisis, 4));
            events.Add(new($"era_{index}_riot", era, index >= (int)Era.Industrial ? "Blackout Riot" : "Fuel Shortage Riot",
                WorldEventKind.Riot, Severity.Major, OutageToRiot - OutageWarning, RiotTiming, 5, 1, 4, WorldUnitKind.Rioter, 0));
        }
        return events.ToArray();
    }
}
