using System.Security.Cryptography;
using System.Text;

namespace PitoRealm.Core;

internal static class WorldSimulation
{
    private static readonly TimeSpan DrillWarning = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan RaidCooldown = TimeSpan.FromDays(14);
    private static readonly TimeSpan RiotCooldown = TimeSpan.FromHours(36);
    // One hour of real event steps.
    private const int DefenderReturnSteps = 6;

    public static void BeginDrill(GameState state, WorldEventRule rule, DateTimeOffset now)
    {
        state.World!.LastEvent = null;
        state.World.Event = Warning(rule, now, drill: true);
        state.SimulatedUntil = now;
    }

    public static bool Advance(GameState state, DateTimeOffset until, bool inclusive,
        Action<string, DateTimeOffset, object>? report = null, bool drill = false,
        DateTimeOffset? activeFrom = null, DateTimeOffset? activeUntil = null)
    {
        WorldData world = state.World!;
        DistrictData city = WorldCity.City(state);
        DateTimeOffset cursor = state.SimulatedUntil;
        bool changed = false;
        if (!drill && world.Event is { TimingRevision: < WorldEventData.CurrentTimingRevision } prior)
        {
            WorldEventRule rule = WorldRules.EventItems[prior.RuleId];
            prior.TimingRevision = WorldEventData.CurrentTimingRevision;
            prior.WarnedAt = until;
            DateTimeOffset earliest = until + rule.Warning;
            if (prior.StartsAt < earliest)
                prior.StartsAt = earliest;
            prior.Started = false;
            prior.Tick = 0;
            prior.Units.Clear();
            prior.LastStructureHits.Clear();
            prior.FirstStructureThreats.Clear();
            report?.Invoke("world_event_rescheduled", until, prior.View(until));
            changed = true;
        }
        while (cursor < until || inclusive && cursor == until)
        {
            if (!drill)
            {
                changed |= WorldFood.Settle(state, cursor, activeFrom, activeUntil, report);
                changed |= Reconcile(state, city, world, cursor, report);
            }
            if (world.Event is { } episode)
            {
                WorldEventRule rule = WorldRules.EventItems[episode.RuleId];
                if (!episode.Started && episode.StartsAt <= cursor)
                {
                    Spawn(city, world, episode, rule, cursor);
                    report?.Invoke("world_event_started", cursor, episode.View(cursor));
                    changed = true;
                }
                if (episode.Started && episode.NextStepAt <= cursor)
                {
                    WorldUtilities.Account(world, city, cursor);
                    Step(city, world, episode, rule, cursor);
                    if (!drill)
                        changed |= Reconcile(state, city, world, cursor, report);
                    changed = true;
                }
                if (episode.Started && (cursor >= episode.RetreatAt ||
                    episode.Units.All(unit => unit.Team != WorldTeam.Hostile || unit.Health == 0) ||
                    !drill && rule.Kind == WorldEventKind.Riot && WorldCity.HasPower(city, world, cursor)))
                {
                    Close(state, world, episode, rule, cursor, report);
                    changed = true;
                    continue;
                }
            }

            DateTimeOffset? next = NextBoundary(state, city, world, cursor, drill);
            if (next is not { } at || at > until || !inclusive && at == until)
                break;
            cursor = at;
        }
        if (!drill && WorldFood.Settle(state, until, activeFrom, activeUntil, report))
        {
            changed = true;
            if (inclusive) Reconcile(state, city, world, until, report);
        }
        state.SimulatedUntil = until;
        return changed;
    }

    internal static DateTimeOffset? NextBoundary(GameState state, DateTimeOffset after, bool drill = false) =>
        NextBoundary(state, WorldCity.City(state), state.World!, after, drill);

    private static DateTimeOffset? NextBoundary(GameState state, DistrictData city, WorldData world, DateTimeOffset after, bool drill)
    {
        DateTimeOffset? next = null;
        void Add(DateTimeOffset? candidate)
        {
            if (candidate is { } date && date > after && (next is null || date < next))
                next = date;
        }
        if (world.Event is { } episode)
        {
            Add(episode.Started ? episode.NextStepAt : episode.StartsAt);
            if (episode.Started)
                Add(episode.RetreatAt);
        }
        if (drill || world.Population == 0)
            return next;
        Add(WorldUtilities.Deadline(world, WorldUtilities.Flow(city, world.Era, world.LegacyUtilities)));
        if (world.Event is null)
        {
            if (state.CompletedMinutes >= world.NoticeAfterMinutes) Add(state.NextNotice);
            if (city.OutageSince is { } outage)
                Add(RiotNotice(outage, world.RiotAllowedAt));
        }
        return next;
    }

    private static DateTimeOffset RiotNotice(DateTimeOffset outage, DateTimeOffset? allowed)
    {
        DateTimeOffset notice = outage + WorldRules.OutageWarning;
        return allowed is { } later && later > notice ? later : notice;
    }

    private static bool Reconcile(GameState state, DistrictData city, WorldData world, DateTimeOffset at,
        Action<string, DateTimeOffset, object>? report)
    {
        bool residents = world.Population > 0;
        bool hasUtilities = WorldCity.HasPower(city, world, at);
        bool changed = false;
        if (residents && !hasUtilities && city.OutageSince is null)
        {
            city.OutageSince = at;
            report?.Invoke("world_outage", at, new { city.OutageSince });
            changed = true;
        }
        if ((!residents || hasUtilities) && city.OutageSince is not null)
        {
            city.OutageSince = null;
            report?.Invoke("world_services_restored", at, new { hasUtilities });
            changed = true;
        }
        if (world.Event is { Started: false } warned &&
            WorldRules.EventItems[warned.RuleId].Kind == WorldEventKind.Riot && city.OutageSince is null)
        {
            warned.EndsAt = at;
            world.Event = null;
            world.LastEvent = warned;
            report?.Invoke("world_event_averted", at, warned.View(at));
            changed = true;
        }
        if (!residents)
        {
            if (state.NextNotice is not null)
            {
                state.NextNotice = null;
                changed = true;
            }
            return changed;
        }
        if (state.NextNotice is null)
        {
            state.NextNotice = world.LegacyUtilities ? at.AddHours(36) : at.AddDays(7);
            changed = true;
        }
        if (world.Event is not null)
            return changed;

        WorldEventRule? rule = null;
        if (city.OutageSince is { } since && RiotNotice(since, world.RiotAllowedAt) <= at)
            rule = WorldRules.Events.First(item => item.Era == world.Era && item.Kind == WorldEventKind.Riot);
        else if (state.NextNotice <= at && state.CompletedMinutes >= world.NoticeAfterMinutes)
        {
            int roll = Draw(state.Seed, state.NextIncident++);
            Severity severity = roll < 45 ? Severity.Minor : roll < 80 ? Severity.Major : Severity.Critical;
            rule = WorldRules.Events.First(item => item.Era == world.Era && item.Kind == WorldEventKind.Raid && item.Severity == severity);
        }
        if (rule is null)
            return changed;
        world.Event = Warning(rule, at, drill: false);
        if (rule.Kind == WorldEventKind.Raid)
            state.NextNotice = world.Event.StartsAt + RaidCooldown;
        report?.Invoke("world_event_warned", at, world.Event.View(at));
        return true;
    }

    private static int Draw(string seed, long ordinal) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(FormattableString.Invariant($"{seed}/world/{ordinal}")))[0] * 100 / 256;

    private static WorldEventData Warning(WorldEventRule rule, DateTimeOffset now, bool drill) => new()
    {
        RuleId = rule.Id, WarnedAt = now, StartsAt = now + (drill ? DrillWarning : rule.Warning), Drill = drill,
        TimingRevision = WorldEventData.CurrentTimingRevision
    };

    private static void Spawn(DistrictData city, WorldData world, WorldEventData episode,
        WorldEventRule rule, DateTimeOffset at)
    {
        episode.Started = true;
        int right = Math.Max(WorldRules.UnitsPerPlot, world.OwnedPlots * WorldRules.UnitsPerPlot) - 1;
        BuildingData[] buildings = city.Buildings.Where(building => building.Condition != Condition.Ruined).ToArray();
        BuildingData[] homes = buildings.Where(building => building.IsHome).ToArray();
        BuildingData[] riotTargets = homes.Length > 0 ? homes : buildings;
        BuildingData[] shelters = buildings.Where(building => (WorldRules.Profile(building.CatalogId)?.ShelterCapacity ?? 0) > 0)
            .ToArray();
        int shelterCapacity = shelters.Sum(building => WorldRules.Profile(building.CatalogId)!.ShelterCapacity);
        WorldResidentView[] residents = WorldCity.Residents(city, world);
        bool riot = rule.Kind == WorldEventKind.Riot;
        int crowdSize = riot ? Math.Min(rule.Units, residents.Length) : 0;
        var joining = Enumerable.Range(0, crowdSize).Select(index => index * residents.Length / crowdSize).ToHashSet();
        var assigned = new HashSet<string>();
        int riotOrdinal = 0;
        for (int i = 0; i < residents.Length; i++)
        {
            WorldResidentView resident = residents[i];
            var (position, facingRight) = resident.At(at);
            BuildingData? home = buildings.FirstOrDefault(building => building.Id == resident.HomeBuildingId);
            if (joining.Contains(i))
            {
                BuildingData? target = riotTargets.Where(building => building.Id != home?.Id && !assigned.Contains(building.Id))
                    .MinBy(building => Math.Abs(WorldCity.Center(building) - position))
                    ?? riotTargets.MinBy(building => Math.Abs(WorldCity.Center(building) - position));
                if (target is not null)
                    assigned.Add(target.Id);
                var rioter = Add(episode, WorldUnitKind.Rioter, WorldTeam.Hostile, position, 2 + rule.Strength * 2, rule.Strength);
                rioter.ResidentId = resident.Id;
                rioter.ResidentKindId = resident.KindId;
                rioter.FacingRight = facingRight;
                rioter.TargetBuildingId = target?.Id;
                rioter.RiotsAgainstVehicles = riotOrdinal++ % 2 == 1;
                continue;
            }
            BuildingData? haven = i < shelterCapacity
                ? shelters.MinBy(building => Math.Abs(WorldCity.Center(building) - position)) : home;
            AddCivilian(episode, haven, resident, position, facingRight);
        }

        RefreshDefense(city, world, episode, rule.Kind, at);
        if (world.Era >= Era.Industrial)
        {
            for (int i = 0; i < WorldRules.RoadVehicles; i++)
            {
                int health = i < world.DamagedVehicles ? 0 : 1;
                WorldUnitData car = Add(episode, WorldUnitKind.Vehicle, WorldTeam.Road,
                    (i + 1) * right / (WorldRules.RoadVehicles + 1), health, 0);
                if (health == 0)
                    car.Action = WorldUnitAction.Disabled;
            }
        }
        if (riot)
            return;
        for (int i = 0; i < rule.Units; i++)
        {
            int spacing = (i / 2) * 24;
            WorldUnitKind kind = rule.Attacker == WorldUnitKind.SiegeRam && i % 3 != 0 ? WorldUnitKind.Raider : rule.Attacker;
            int position = kind == WorldUnitKind.ArmedCrew
                ? (i < (rule.Units + 1) / 2 ? Math.Min(right, i * 16) : Math.Max(0, right - spacing))
                : i % 2 == 0 ? Math.Min(right, spacing) : Math.Max(0, right - spacing);
            var attacker = Add(episode, kind, WorldTeam.Hostile, position, 2 + rule.Strength * 2, rule.Strength);
            attacker.FacingRight = position < right / 2;
        }
    }

    public static void WelcomeResidents(DistrictData city, WorldData world, int firstResidentId, DateTimeOffset at)
    {
        if (world.Event is not { Started: true } episode)
            return;

        int places = WorldRules.VisibleResidents - episode.Units.Count(unit => unit.Health > 0 &&
            unit.Kind is WorldUnitKind.Civilian or WorldUnitKind.Rioter);
        if (places <= 0)
            return;
        foreach (WorldResidentView resident in WorldCity.Residents(city, world)
            .Where(person => person.Id >= firstResidentId).Take(places))
        {
            var (position, facingRight) = resident.At(at);
            BuildingData? haven = city.Buildings.Find(building => building.Id == resident.HomeBuildingId);
            AddCivilian(episode, haven, resident, position, facingRight);
        }
    }

    private static void AddCivilian(WorldEventData episode, BuildingData? refuge, WorldResidentView resident,
        int position, bool facingRight)
    {
        var civilian = Add(episode, WorldUnitKind.Civilian, WorldTeam.Civilian, position, 1, 0);
        civilian.ResidentId = resident.Id;
        civilian.ResidentKindId = resident.KindId;
        civilian.FacingRight = facingRight;
        civilian.Destination = refuge is null ? position : WorldCity.Center(refuge);
        civilian.BuildingId = refuge?.Id;
        civilian.Action = WorldUnitAction.Fleeing;
    }

    private static void RefreshDefense(DistrictData city, WorldData world, WorldEventData episode,
        WorldEventKind kind, DateTimeOffset at)
    {
        // A riot follows an outage, so posts answer it at full strength instead of losing a point to it.
        bool power = kind == WorldEventKind.Riot || WorldCity.HasPower(city, world, at);
        // Each post's latest unit answers for it; a fallen unit is replaced after a pause.
        var forces = episode.Units.Where(unit => unit.Team == WorldTeam.Defender && unit.TransportId is null)
            .GroupBy(unit => unit.BuildingId!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Last(), StringComparer.Ordinal);
        foreach (WorldUnitData fallen in forces.Values.Where(unit => unit.Health == 0 && unit.FellAtTick is null))
            fallen.FellAtTick = episode.Tick;
        var posts = city.Buildings.Where(building => building.Item.Kind is BuildingKind.Police or BuildingKind.Army)
            .ToDictionary(building => building.Id, StringComparer.Ordinal);
        int stocked = world.DefenseKits.GetValueOrDefault(world.Era);
        if (episode.SupplyBonus == 0 && stocked > 0 && posts.Values.Any(post =>
            post.Item.Kind == BuildingKind.Army && WorldCity.Defense(post, power) > 0 &&
            (!forces.TryGetValue(post.Id, out WorldUnitData? unit) || unit.Health > 0)))
        {
            world.DefenseKits[world.Era] = stocked - 1;
            episode.SupplyBonus = WorldRules.Kit(world.Era).Bonus;
        }
        foreach (var (id, defender) in forces)
        {
            if (!posts.TryGetValue(id, out BuildingData? post) || post.Condition == Condition.Ruined)
            {
                defender.Health = 0;
                defender.Action = WorldUnitAction.Disabled;
                continue;
            }
            int points = WorldCity.Defense(post, power);
            defender.Strength = points == 0 ? 0 : DefenderStrength(points, episode.SupplyBonus);
            if (points == 0 && defender.Health > 0)
                defender.Action = WorldUnitAction.Stopped;
        }
        int count = forces.Values.Count(unit => unit.Health > 0);
        foreach (BuildingData post in posts.Values)
        {
            int points = WorldCity.Defense(post, power);
            if (points == 0 || count >= 18 || forces.TryGetValue(post.Id, out WorldUnitData? present) &&
                (present.Health > 0 || episode.Tick - present.FellAtTick < DefenderReturnSteps))
                continue;
            WorldUnitData unit = Add(episode, WorldCity.DefenseUnit(post), WorldTeam.Defender, WorldCity.Center(post),
                4 + points + 2 * episode.SupplyBonus, DefenderStrength(points, episode.SupplyBonus));
            unit.BuildingId = post.Id;
            count++;
        }
    }

    private static int DefenderStrength(int points, int supplyBonus) => 1 + points / 2 + supplyBonus;

    private static WorldUnitData Add(WorldEventData episode, WorldUnitKind kind, WorldTeam team, int position,
        int health, int strength)
    {
        var actor = new WorldUnitData
        {
            Id = episode.Units.Count == 0 ? 1 : episode.Units[^1].Id + 1,
            Team = team, Kind = kind, Position = position,
            PreviousPosition = position, Health = health, Strength = strength, Action = WorldUnitAction.Moving
        };
        episode.Units.Add(actor);
        return actor;
    }

    private static void Step(DistrictData city, WorldData world, WorldEventData episode, WorldEventRule rule, DateTimeOffset at)
    {
        episode.Tick++;
        RefreshDefense(city, world, episode, rule.Kind, at);
        bool damageAllowed = at >= episode.FirstDamageAt;
        int breakInterval = (int)Math.Ceiling(episode.Timing.DamageInterval / episode.Timing.Step);
        int previousVehicleHits = episode.VehiclesHit;
        WorldUnitData[] units = episode.Units.ToArray();
        BuildingData[] buildings = city.Buildings.ToArray();
        foreach (WorldUnitData actor in units)
        {
            actor.PreviousPosition = actor.Position;
            actor.TargetPosition = null;
        }
        foreach (WorldUnitData civilian in units.Where(unit => unit.Team == WorldTeam.Civilian && unit.Health > 0))
        {
            if (!buildings.Any(building => building.Id == civilian.BuildingId && building.Condition != Condition.Ruined))
            {
                BuildingData? refuge = buildings.Where(building => building.Condition != Condition.Ruined)
                    .MinBy(building => Math.Abs(WorldCity.Center(building) - civilian.Position));
                civilian.BuildingId = refuge?.Id;
                civilian.Destination = refuge is not null ? WorldCity.Center(refuge) :
                    civilian.Position < world.OwnedPlots * WorldRules.UnitsPerPlot / 2 ? 0 : world.OwnedPlots * WorldRules.UnitsPerPlot - 1;
            }
            Move(civilian, civilian.Destination, 36, WorldUnitAction.Fleeing);
            if (civilian.Position == civilian.Destination && civilian.BuildingId is not null)
                civilian.Action = WorldUnitAction.Sheltered;
        }

        foreach (WorldUnitData defender in units.Where(unit => unit.Team == WorldTeam.Defender && unit.Health > 0 && unit.Strength > 0))
        {
            WorldUnitData? enemy = Near(units, defender, WorldTeam.Hostile);
            if (enemy is null)
                continue;
            if (defender.Kind == WorldUnitKind.PoliceCar)
            {
                DispatchPatrol(defender, enemy, episode, world.OwnedPlots * WorldRules.UnitsPerPlot - 1);
                continue;
            }
            var (range, speed) = defender.Kind switch
            {
                WorldUnitKind.Helicopter => (185, 240),
                WorldUnitKind.Drone => (145, 220),
                WorldUnitKind.Gunner or WorldUnitKind.Patrol => (94, 96),
                WorldUnitKind.Mammoth => (24, 155),
                WorldUnitKind.Sentinel => (86, 60),
                WorldUnitKind.Guard => (105, 74),
                _ => (35, 118)
            };
            if (rule.Kind == WorldEventKind.Riot)
                range = 28;
            if (Math.Abs(defender.Position - enemy.Position) > range)
                Move(defender, enemy.Position, speed, speed == 0 ? WorldUnitAction.Stopped : WorldUnitAction.Moving);
            else if (rule.Kind != WorldEventKind.Riot || enemy.HasVandalized)
                Hit(defender, enemy);
            else
                defender.Action = WorldUnitAction.Stopped;
        }

        foreach (WorldUnitData enemy in units.Where(unit => unit.Team == WorldTeam.Hostile && unit.Health > 0))
        {
            if (rule.Kind == WorldEventKind.Riot)
            {
                StepRioter(enemy, units, buildings, episode, rule, damageAllowed, breakInterval);
                continue;
            }
            bool ranged = enemy.Kind is WorldUnitKind.ArmedCrew or WorldUnitKind.Robot or WorldUnitKind.Drone or WorldUnitKind.Alien;
            int range = ranged ? 95 : 36;
            WorldUnitData? defender = Near(units, enemy, WorldTeam.Defender, canReachAir: ranged);
            if (defender is not null && Math.Abs(defender.Position - enemy.Position) <= range &&
                enemy.Kind is not (WorldUnitKind.SiegeRam or WorldUnitKind.SteamEngine))
            {
                Hit(enemy, defender);
                continue;
            }
            WorldUnitData? civilian = Near(units, enemy, WorldTeam.Civilian);
            if (damageAllowed && civilian is not null && episode.CivilianLosses < rule.MaximumLosses && enemy.Kind is not (WorldUnitKind.Drone or WorldUnitKind.Mammoth
                or WorldUnitKind.SiegeRam or WorldUnitKind.SteamEngine) &&
                Math.Abs(civilian.Position - enemy.Position) <= 26)
            {
                Hit(enemy, civilian);
                if (civilian.Health == 0 && world.Residents.RemoveAll(person => person.Id == civilian.ResidentId) > 0)
                {
                    GarageRules.Release(world, civilian.ResidentId);
                    episode.CivilianLosses++;
                    world.CivilianLosses++;
                }
                continue;
            }

            BuildingData? target = buildings.Where(building => CanDamage(building, episode, rule))
                .MinBy(building => Math.Abs(WorldCity.Center(building) - enemy.Position) -
                    TargetPriority(enemy.Kind, building.Item.Kind));
            if (target is null)
            {
                enemy.Action = WorldUnitAction.Stopped;
                continue;
            }
            enemy.TargetBuildingId = target.Id;
            int destination = WorldCity.Center(target);
            var (reach, speed) = enemy.Kind switch
            {
                WorldUnitKind.ArmedCrew => (64, 142),
                WorldUnitKind.SiegeRam => (15, 57),
                WorldUnitKind.SteamEngine => (15, 190),
                WorldUnitKind.Alien or WorldUnitKind.Drone => (110, 218),
                WorldUnitKind.Mammoth => (28, 92),
                _ => (28, 135)
            };
            if (Math.Abs(destination - enemy.Position) > reach)
                Move(enemy, destination, Math.Min(speed, Math.Abs(destination - enemy.Position) - reach));
            else if (damageAllowed && (enemy.Kind != WorldUnitKind.SiegeRam || (episode.Tick + enemy.Id) % 2 == 0))
                DamageBuilding(enemy, target, episode, breakInterval);
            else
                enemy.Action = WorldUnitAction.Stopped;
        }
        world.DamagedVehicles += episode.VehiclesHit - previousVehicleHits;
    }

    private static void DispatchPatrol(WorldUnitData car, WorldUnitData enemy, WorldEventData episode, int right)
    {
        if (car.DeployedAtTick is not null)
        {
            car.Action = WorldUnitAction.Stopped;
            return;
        }
        if (car.Action != WorldUnitAction.Deploying)
        {
            int distance = enemy.Position - car.Position;
            if (Math.Abs(distance) > 65)
                Move(car, enemy.Position - Math.Sign(distance) * 60, 220);
            if (Math.Abs(car.Position - enemy.Position) <= 65)
                car.Action = WorldUnitAction.Deploying;
            return;
        }
        car.DeployedAtTick = episode.Tick;
        car.Action = WorldUnitAction.Stopped;
        int side = enemy.Position >= car.Position ? 1 : -1;
        for (int i = 0; i < 2; i++)
        {
            int position = Math.Clamp(car.Position + side * (22 + 26 * i), 0, Math.Max(0, right));
            var officer = Add(episode, WorldUnitKind.Patrol, WorldTeam.Defender, car.Position,
                2, i == 0 ? car.Strength : 1);
            officer.TransportId = car.Id;
            Move(officer, position, 48, WorldUnitAction.Deploying);
        }
    }

    private static void StepRioter(WorldUnitData person, WorldUnitData[] units, BuildingData[] buildings,
        WorldEventData episode, WorldEventRule rule, bool damageAllowed, int breakInterval)
    {
        if (damageAllowed && person.HasReachedRiotHome && (person.RiotsAgainstVehicles ?? person.Id % 2 == 0) &&
            person.TargetBuildingId is { } door && episode.BuildingsHit.Contains(door) &&
            Near(units, person, WorldTeam.Road) is { } vehicle)
        {
            if (Math.Abs(vehicle.Position - person.Position) > 23)
                Move(person, vehicle.Position, 90);
            else
            {
                Hit(person, vehicle);
                person.HasVandalized = true;
                episode.VehiclesHit++;
            }
            return;
        }

        BuildingData? home = buildings.FirstOrDefault(building => building.Id == person.TargetBuildingId &&
            CanDamage(building, episode, rule))
            ?? buildings.Where(building => building.IsHome && CanDamage(building, episode, rule))
                .MinBy(building => Math.Abs(WorldCity.Center(building) - person.Position))
            ?? buildings.Where(building => CanDamage(building, episode, rule))
                .MinBy(building => Math.Abs(WorldCity.Center(building) - person.Position));
        if (home is null)
        {
            person.Action = WorldUnitAction.Protesting;
            return;
        }
        person.TargetBuildingId = home.Id;
        int destination = WorldCity.Center(home);
        if (Math.Abs(destination - person.Position) > 26)
        {
            Move(person, destination, 80);
            return;
        }

        person.HasReachedRiotHome = true;
        if (damageAllowed)
            DamageBuilding(person, home, episode, breakInterval);
        else
            person.Action = WorldUnitAction.Protesting;
    }

    private static bool CanDamage(BuildingData building, WorldEventData episode, WorldEventRule rule) =>
        building.Condition != Condition.Ruined &&
        (episode.BuildingsHit.Count < rule.MaximumBuildings || episode.BuildingsHit.Contains(building.Id));

    private static void DamageBuilding(WorldUnitData source, BuildingData building, WorldEventData episode, int breakInterval)
    {
        source.Action = WorldUnitAction.Attacking;
        source.TargetPosition = WorldCity.Center(building);
        if (source.TargetPosition != source.Position)
            source.FacingRight = source.TargetPosition > source.Position;
        episode.FirstStructureThreats.TryAdd(building.Id, episode.Tick);
        if (episode.LastStructureHits.TryGetValue(building.Id, out int previous) && episode.Tick - previous < breakInterval)
            return;
        // Existing cracks cannot skip the response window for this building.
        if (building.Condition == Condition.Critical &&
            episode.Tick - episode.FirstStructureThreats[building.Id] < 3 * breakInterval)
            return;
        building.Condition = WorldRules.Damage(building.Condition);
        source.HasVandalized = true;
        if (!episode.BuildingsHit.Contains(building.Id))
            episode.BuildingsHit.Add(building.Id);
        episode.LastStructureHits[building.Id] = episode.Tick;
    }

    private static int TargetPriority(WorldUnitKind unit, BuildingKind building) => (unit, building) switch
    {
        (WorldUnitKind.Mammoth, BuildingKind.Housing) => 125,
        (WorldUnitKind.Raider, BuildingKind.Civic or BuildingKind.Power) => 200,
        (WorldUnitKind.ArmedCrew, BuildingKind.Civic or BuildingKind.Decor) => 260,
        (WorldUnitKind.SiegeRam, BuildingKind.Army) => 320,
        (WorldUnitKind.Automaton or WorldUnitKind.SteamEngine, BuildingKind.Power or BuildingKind.Capacity) => 250,
        (WorldUnitKind.Robot or WorldUnitKind.Drone or WorldUnitKind.Alien, BuildingKind.Army or BuildingKind.Power) => 260,
        _ => 0
    };

    private static WorldUnitData? Near(WorldUnitData[] units, WorldUnitData actor, WorldTeam team, bool canReachAir = true) =>
        units.Where(unit => unit.Team == team && unit.Health > 0 && unit.Action != WorldUnitAction.Sheltered &&
                (canReachAir || unit.Kind is not (WorldUnitKind.Helicopter or WorldUnitKind.Drone)) &&
                unit.Kind != WorldUnitKind.PoliceCar)
            .MinBy(unit => Math.Abs(unit.Position - actor.Position));

    private static void Move(WorldUnitData actor, int destination, int speed, WorldUnitAction action = WorldUnitAction.Moving)
    {
        if (destination != actor.Position)
            actor.FacingRight = destination > actor.Position;
        actor.Position += Math.Clamp(destination - actor.Position, -speed, speed);
        actor.Action = action;
    }

    private static void Hit(WorldUnitData source, WorldUnitData target)
    {
        source.Action = WorldUnitAction.Attacking;
        source.TargetPosition = target.Position;
        if (target.Position != source.Position)
            source.FacingRight = target.Position > source.Position;
        target.Health = Math.Max(0, target.Health - source.Strength);
        if (target.Health == 0)
            target.Action = WorldUnitAction.Disabled;
    }

    private static void Close(GameState state, WorldData world, WorldEventData episode, WorldEventRule rule, DateTimeOffset at,
        Action<string, DateTimeOffset, object>? report)
    {
        episode.EndsAt = at;
        world.LastEvent = episode;
        world.Event = null;
        if (rule.Kind == WorldEventKind.Riot)
            world.RiotAllowedAt = at + RiotCooldown;
        else
        {
            state.NextNotice = world.LegacyUtilities ? at.AddHours(60) : at + RaidCooldown;
            if (!world.LegacyUtilities) world.NoticeAfterMinutes = state.CompletedMinutes + 28 * 60;
        }
        report?.Invoke("world_event_ended", at, episode.View(at));
    }
}
