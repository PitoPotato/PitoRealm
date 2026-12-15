using PitoRealm.Core;

// Locks the event balance approved in cluster 4. Each check runs the engine's own event code on a sample
// street: homes, a power source, a shelter, 24 residents and some military posts of the city's era.
internal static class EventBalance
{
    private static readonly DateTimeOffset Start = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);

    internal sealed record Outcome(int Attackers, int Stopped, int Ruined, int Losses, int Sheltered);

    public static void DefenseScales()
    {
        foreach (Era era in Enum.GetValues<Era>())
        {
            Outcome minor = Run(era, Severity.Minor, posts: 1);
            Check(minor.Stopped == minor.Attackers && minor.Ruined == 0, $"{era}: one post stops a minor raid ({minor})");
            Outcome major = Run(era, Severity.Major, posts: 2);
            Check(major.Stopped == major.Attackers, $"{era}: two posts stop a major raid ({major})");
            if (era >= Era.Stone)
            {
                Outcome critical = Run(era, Severity.Critical, posts: 3, kit: true);
                Check(critical.Stopped == critical.Attackers, $"{era}: three posts and a kit stop a critical raid ({critical})");
            }
            Outcome open = Run(era, Severity.Critical, posts: 0);
            Check(open.Stopped == 0 && open.Ruined >= 4, $"{era}: an undefended street still pays for a critical raid ({open})");
        }
        Outcome landing = Run(Era.Future, Severity.Critical, posts: 3, kit: true);
        Check(landing is { Attackers: 8, Stopped: 8, Ruined: 0, Losses: 0 }, $"the Alien Landing is held ({landing})");
        Outcome gate = Run(Era.Bronze, Severity.Critical, posts: 1);
        Check(gate is { Stopped: 8, Ruined: <= 1 }, $"a Bronze City Gate leaves its post to fight ({gate})");
        Check(Run(Era.Primitive, Severity.Critical, posts: 0).Attackers == 5, "the first eras face two thirds of the attackers");
    }

    public static void LossesAndShelters()
    {
        foreach (WorldEventRule rule in WorldRules.Events)
            foreach (int posts in new[] { 0, 1, 2 })
            {
                Outcome outcome = Run(rule, posts, kit: false);
                Check(outcome.Losses <= rule.MaximumLosses, $"{rule.Id} with {posts} posts loses at most {rule.MaximumLosses} ({outcome})");
            }
        Check(WorldRules.Events.Where(rule => rule.Kind == WorldEventKind.Raid)
            .All(rule => rule.MaximumLosses == rule.Severity switch { Severity.Minor => 1, Severity.Major => 2, _ => 4 }),
            "loss caps are 1, 2 and 4 by severity");
        Outcome modern = Run(Era.Modern, Severity.Minor, posts: 0);
        Check(modern.Sheltered == 16, $"an Evacuation Center takes the 16 residents it lists ({modern})");
    }

    public static void RiotsAndDrills()
    {
        foreach (Era era in Enum.GetValues<Era>())
        {
            WorldEventRule riot = WorldRules.Events.Single(rule => rule.Era == era && rule.Kind == WorldEventKind.Riot);
            Outcome guarded = Run(riot, posts: 1, kit: false);
            Check(guarded.Stopped == guarded.Attackers, $"{era}: the army answers a riot ({guarded})");
        }
        foreach (WorldEventRule rule in WorldRules.Events.Where(rule => rule.Kind == WorldEventKind.Raid))
            foreach (int posts in new[] { 1, 3 })
            {
                Outcome real = Run(rule, posts, kit: true);
                Outcome drill = Run(rule, posts, kit: true, drill: true);
                Outcome live = Run(rule, posts, kit: true, stride: TimeSpan.FromMinutes(7));
                Check(drill == real, $"{rule.Id} drill matches the real event ({drill} vs {real})");
                Check(live == real, $"{rule.Id} played live matches skipping ahead ({live} vs {real})");
            }
        WorldEventTiming critical = WorldRules.DrillTiming(WorldRules.EventItems["era_6_critical"].Timing);
        Check(critical == new WorldEventTiming(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(6),
            TimeSpan.FromSeconds(96)), "a critical drill plays 96 one-second steps");
    }

    public static void DefenderStrength()
    {
        GameState state = Street(Era.Future, posts: 1, kit: false);
        WorldEventData episode = Begin(state, WorldRules.EventItems["era_6_minor"], drill: false);
        WorldSimulation.Advance(state, Start + episode.Timing.Step, inclusive: false, drill: true);
        WorldUnitData drone = episode.Units.Single(unit => unit is { Team: WorldTeam.Defender, Kind: WorldUnitKind.Drone });
        Check(drone is { Health: 12, Strength: 5 }, $"a drone has 12 health and 5 strength ({drone.Health}/{drone.Strength})");

        state = Street(Era.Future, posts: 1, kit: true);
        episode = Begin(state, WorldRules.EventItems["era_6_minor"], drill: false);
        WorldSimulation.Advance(state, Start + episode.Timing.Step, inclusive: false, drill: true);
        drone = episode.Units.Single(unit => unit is { Team: WorldTeam.Defender, Kind: WorldUnitKind.Drone });
        Check(drone is { Health: 18, Strength: 8 }, $"a Drone Battery Crate adds 6 health and 3 strength ({drone.Health}/{drone.Strength})");

        state = Street(Era.Future, posts: 1, kit: false);
        episode = Begin(state, WorldRules.EventItems["era_6_critical"], drill: false);
        WorldSimulation.Advance(state, Start + episode.Timing.Duration, inclusive: false, drill: true);
        int drones = episode.Units.Count(unit => unit is { Team: WorldTeam.Defender, Kind: WorldUnitKind.Drone });
        Check(drones > 1, $"a hangar sends another drone after its first one falls ({drones})");
    }

    private static Outcome Run(Era era, Severity severity, int posts, bool kit = false) =>
        Run(WorldRules.Events.Single(rule => rule.Era == era && rule.Kind == WorldEventKind.Raid && rule.Severity == severity),
            posts, kit);

    private static Outcome Run(WorldEventRule rule, int posts, bool kit, bool drill = false, TimeSpan? stride = null)
    {
        GameState state = Street(rule.Era, posts, kit);
        WorldEventData episode = Begin(state, rule, drill);
        DateTimeOffset end = Start + episode.Timing.Duration + episode.Timing.Step;
        int sheltered = 0;
        void Count()
        {
            if (sheltered == 0 && state.World!.Event is { Started: true } active)
                sheltered = active.Units.Count(unit => unit.Kind == WorldUnitKind.Civilian &&
                    WorldRules.Profile(state.Districts[0].Buildings.Find(building => building.Id == unit.BuildingId)?.CatalogId ?? "")
                        ?.ShelterCapacity > 0);
        }
        WorldSimulation.Advance(state, Start + episode.Timing.Step, inclusive: false, drill: true);
        Count();
        if (stride is { } step)
            for (DateTimeOffset at = Start + step; at < end; at += step)
                WorldSimulation.Advance(state, at, inclusive: false, drill: true);
        WorldSimulation.Advance(state, end, inclusive: true, drill: true);
        WorldEventData last = state.World!.LastEvent!;
        return new(last.Units.Count(unit => unit.Team == WorldTeam.Hostile),
            last.Units.Count(unit => unit.Team == WorldTeam.Hostile && unit.Health == 0),
            state.Districts[0].Buildings.Count(building => building.Condition == Condition.Ruined), last.CivilianLosses, sheltered);
    }

    private static WorldEventData Begin(GameState state, WorldEventRule rule, bool drill)
    {
        // A riot follows an outage, so its street runs without utilities.
        state.World!.DrillUtilitiesCut = rule.Kind == WorldEventKind.Riot;
        state.World.Event = new WorldEventData
        {
            RuleId = rule.Id, WarnedAt = Start, StartsAt = Start, Drill = drill,
            TimingRevision = WorldEventData.CurrentTimingRevision
        };
        return state.World.Event;
    }

    private static GameState Street(Era era, int posts, bool kit)
    {
        GameState state = GameState.Create("event-balance", Start);
        DistrictData city = state.Districts[0];
        city.Buildings.Clear();
        int lot = 0;
        void Put(string id)
        {
            city.Buildings.Add(new BuildingData { Id = $"b{city.Buildings.Count + 1}", CatalogId = id, Lot = lot });
            lot += WorldRules.Footprint(WorldRules.Items[id].Building);
        }
        string Native(BuildingKind kind) => WorldRules.Catalog.First(item => item.Era == era && item.Building.Kind == kind &&
            item.ShelterCapacity == 0 && (kind != BuildingKind.Power || item.FuelProductionPerHour > 0 || item.EnergyGenerationPerHour > 0))
            .Building.Id;
        string home = Native(BuildingKind.Housing);
        Put(home);
        Put(Native(BuildingKind.Power));
        for (int i = 0; i < posts; i++)
        {
            Put(Native(BuildingKind.Army));
            Put(home);
        }
        if (era >= Era.Modern)
            Put("modern_police");
        if (WorldRules.Catalog.Where(item => item.Era <= era && item.ShelterCapacity > 0).MaxBy(item => item.Era) is { } shelter)
            Put(shelter.Building.Id);
        Put(home);
        Put(home);
        state.World = new WorldData
        {
            Era = era, OwnedPlots = lot + 1, UtilityUnitTicks = long.MaxValue / 4, UtilityAccountedAt = Start,
            NextResidentId = 25
        };
        for (int id = 1; id <= 24; id++)
            state.World.Residents.Add(new ResidentData(id, WorldRules.StandardResident(era).Id));
        if (kit)
            state.World.DefenseKits[era] = 1;
        return state;
    }

    private static void Check(bool condition, string expectation)
    {
        if (!condition)
            throw new Exception($"Expected: {expectation}.");
    }
}
