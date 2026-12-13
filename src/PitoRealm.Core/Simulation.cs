using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace PitoRealm.Core;

internal static class Simulation
{
    public static void Advance(ChangeSet changes, DateTimeOffset until, bool inclusive = true)
    {
        GameState state = changes.State;
        if (state.World is not null)
        {
            bool advanced = WorldSimulation.Advance(state, until, inclusive,
                (type, at, data) => changes.Record(type, at, data),
                activeFrom: changes.ActiveFoodFrom, activeUntil: changes.ActiveFoodUntil);
            changes.Dirty |= advanced;
            return;
        }
        while (NextBoundary(state) is { } next && (next < until || inclusive && next == until))
        {
            DateTimeOffset at = next < state.SimulatedUntil ? state.SimulatedUntil : next;
            Tick(changes, at);
            state.SimulatedUntil = at;
        }
        state.SimulatedUntil = until;
    }

    internal static DateTimeOffset? NextBoundary(GameState state, DateTimeOffset now) =>
        state.World is null ? NextBoundary(state) : WorldSimulation.NextBoundary(state, now);

    private static DateTimeOffset? NextBoundary(GameState state)
    {
        DateTimeOffset? next = state.Pending?.ResolvesAt;
        foreach (DistrictData district in state.Districts)
        {
            DateTimeOffset? districtBoundary = district.Status switch
            {
                DistrictStatus.Active when district.OutageSince is { } outage => district.OutageStage switch
                {
                    0 => outage + Rules.DamageAfter,
                    1 => outage + Rules.RuinAfter,
                    _ => null
                },
                DistrictStatus.Active => district.ReserveUntil,
                DistrictStatus.Recovering => district.RecoveryUntil,
                _ => null
            };
            if (districtBoundary is { } boundary && (next is null || boundary < next))
                next = boundary;
        }
        return next;
    }

    private static void Tick(ChangeSet changes, DateTimeOffset at)
    {
        GameState state = changes.State;
        foreach (DistrictData district in state.Districts)
        {
            if (district.Status == DistrictStatus.Recovering && district.RecoveryUntil <= at)
                PutToSleep(changes, district, at);

            ReconcileDistrict(changes, district, at);
            ApplyDecay(changes, district, at);
        }

        if (state.Pending is { } pending && pending.ResolvesAt <= at)
            Resolve(changes, pending, at);
    }

    public static void ReconcileDistrict(ChangeSet changes, DistrictData district, DateTimeOffset at)
    {
        GameState state = changes.State;
        if (district.Status == DistrictStatus.Active && !district.HasResidents)
            PutToSleep(changes, district, at);

        if (district.HasResidents &&
            (district.Status == DistrictStatus.Planned ||
             district.Status == DistrictStatus.Recovering && district.HasServices(at)))
        {
            if (district.Status == DistrictStatus.Planned)
            {
                if (district.Id == 1 && !state.StarterGrantUsed)
                {
                    state.StarterGrantUsed = true;
                    district.HeldReserveTicks = Rules.Pack.Ticks;
                }
                district.ReserveUntil = at.AddTicks(district.HeldReserveTicks);
                district.HeldReserveTicks = 0;
            }
            district.Status = DistrictStatus.Active;
            district.RecoveryUntil = null;
            if (district.Id == 2 && state.NextNotice is null)
                SetNextNotice(state, at, 48);
            changes.Record("district_activated", at, new { districtId = district.Id, district.ReserveUntil });
        }

        if (district.Status != DistrictStatus.Active)
            return;

        if (district.HasServices(at))
        {
            if (district.OutageSince is not null)
            {
                district.OutageSince = null;
                district.OutageStage = 0;
                changes.Record("utilities_restored", at, new { districtId = district.Id });
            }
        }
        else if (district.OutageSince is null)
        {
            district.OutageSince = at;
            district.OutageStage = 0;
            changes.Record("utilities_lost", at, new
            {
                districtId = district.Id, power = district.HasPower(at), water = district.HasWater(at)
            });
        }
    }

    private static void PutToSleep(ChangeSet changes, DistrictData district, DateTimeOffset at)
    {
        district.HeldReserveTicks = district.ReserveAt(at);
        district.ReserveUntil = null;
        district.RecoveryUntil = null;
        district.OutageSince = null;
        district.OutageStage = 0;
        district.Status = DistrictStatus.Dormant;
        changes.Record("district_dormant", at, new { districtId = district.Id });
    }

    private static void ApplyDecay(ChangeSet changes, DistrictData district, DateTimeOffset at)
    {
        if (district.OutageSince is not { } start)
            return;

        TimeSpan elapsed = at - start;
        int stage = elapsed >= Rules.RuinAfter ? 2 : elapsed >= Rules.DamageAfter ? 1 : 0;
        if (stage <= district.OutageStage)
            return;

        district.OutageStage = stage;
        Condition condition = stage == 2 ? Condition.Ruined : Condition.Damaged;
        BuildingData[] affected = district.Buildings.Where(building =>
            building.Item.Kind is BuildingKind.Housing or BuildingKind.Civic &&
            building.Condition < condition).ToArray();
        foreach (BuildingData building in affected)
            building.Condition = condition;

        changes.Record("outage_decay", at, new
        {
            districtId = district.Id, startedAt = start, stage, affected = affected.Select(item => item.Id).ToArray()
        });
        ReconcileDistrict(changes, district, at);
    }

    public static void AddPack(ChangeSet changes, DistrictData district, DateTimeOffset at, bool automatic)
    {
        long reserve = district.ReserveAt(at);
        if (district.Status == DistrictStatus.Dormant)
            StartRecovery(district, at, reserve + Rules.Pack.Ticks);
        else
            district.ReserveUntil = at.AddTicks(reserve + Rules.Pack.Ticks);

        changes.Record("utility_pack", at, new { districtId = district.Id, automatic, district.ReserveUntil }, new(-1));
        ReconcileDistrict(changes, district, at);
    }

    public static void StartRecovery(DistrictData district, DateTimeOffset at, long reserveTicks)
    {
        district.HeldReserveTicks = 0;
        district.ReserveUntil = at.AddTicks(reserveTicks);
        district.RecoveryUntil = at.AddTicks(Math.Min(reserveTicks, Rules.Pack.Ticks));
        district.Status = DistrictStatus.Recovering;
    }

    public static void AutoTopUp(ChangeSet changes, DateTimeOffset at)
    {
        GameState state = changes.State;
        if (state.World is not null)
        {
            if (state.AutoTopUp)
                WorldCity.AddPack(changes, at, automatic: true);
            return;
        }
        if (!state.AutoTopUp || state.Wallet.Copper == 0)
            return;

        DistrictData? district = state.Districts.Where(district => district.Status == DistrictStatus.Active &&
                district.HasSources && district.ReserveAt(at) <= Rules.LowReserve.Ticks)
            .OrderBy(district => district.ReserveUntil).ThenBy(district => district.Id).FirstOrDefault();
        if (district is not null)
            AddPack(changes, district, at, automatic: true);
    }

    private static void SetNextNotice(GameState state, DateTimeOffset at, int minimumHours) =>
        state.NextNotice = at.AddHours(minimumHours + Draw(state, "delay", 49));

    private static int Draw(GameState state, string label, int count)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(FormattableString.Invariant($"{state.Seed}|{state.NextIncident}|{label}"));
        return (int)(BinaryPrimitives.ReadUInt32BigEndian(SHA256.HashData(bytes)) % (uint)count);
    }

    public static void MaybeWarn(ChangeSet changes, DateTimeOffset at)
    {
        GameState state = changes.State;
        if (state.World is not null)
            return;
        if (state.Pending is not null || state.NextNotice is not { } notice || at < notice)
            return;

        DistrictData[] active = state.Districts.Where(district => district.Status == DistrictStatus.Active)
            .OrderBy(district => district.Id).ToArray();
        var choices = Rules.Incidents.Where(rule => active.Length >= rule.MinimumActiveDistricts)
            .Select(rule => (Rule: rule, Districts: active.Where(district =>
                district.Id >= 2 && district.Buildings.Any(building => CanTarget(rule, building))).ToArray()))
            .Where(choice => choice.Districts.Length > 0).ToArray();
        if (choices.Length == 0)
            return;

        int roll = Draw(state, "kind", choices.Sum(choice => choice.Rule.Weight));
        foreach (var choice in choices)
        {
            if (roll >= choice.Rule.Weight)
            {
                roll -= choice.Rule.Weight;
                continue;
            }
            DistrictData district = choice.Districts[Draw(state, "district", choice.Districts.Length)];
            var targets = district.Buildings.Where(building => CanTarget(choice.Rule, building))
                .OrderBy(building => building.Id, StringComparer.Ordinal).Select(building => building.Id).ToList();
            var incident = new IncidentData
            {
                Sequence = state.NextIncident,
                RuleId = choice.Rule.Id,
                DistrictId = district.Id,
                WarnedAt = at,
                ResolvesAt = at + Rules.WarnLead,
                Threat = choice.Rule.Threat
            };
            while (incident.Targets.Count < choice.Rule.MaximumTargets && targets.Count > 0)
            {
                int selected = Draw(state, $"target:{incident.Targets.Count}", targets.Count);
                incident.Targets.Add(targets[selected]);
                targets.RemoveAt(selected);
            }
            state.NextIncident++;
            state.Pending = incident;
            changes.Record("incident_warned", at, incident.ToView());
            return;
        }
    }

    private static bool CanTarget(IncidentRule rule, BuildingData building) =>
        building.Condition != Condition.Ruined && (building.IsHome ||
            rule.TargetsUtilities && building.Item.Kind is BuildingKind.Power or BuildingKind.Water or BuildingKind.Capacity);

    public static int Protection(DistrictData district, ProtectionKind kind, DateTimeOffset at)
    {
        BuildingData? facility = district.Facility(kind == ProtectionKind.Police ? BuildingKind.Police : BuildingKind.Army);
        return facility is null ? 0
            : Rules.ProtectionPoints(facility.Item.ServiceLevel, facility.Condition, district.HasServices(at));
    }

    private static (IncidentForecast Forecast, BuildingData[] Targets) Evaluate(
        DistrictData district, IncidentData incident, DateTimeOffset at)
    {
        if (district.Status != DistrictStatus.Active)
            return (new(0, 0, false), []);

        IncidentRule rule = Rules.Incidents.First(item => item.Id == incident.RuleId);
        BuildingData[] targets = incident.Targets.Select(id => district.Buildings.Find(building => building.Id == id))
            .OfType<BuildingData>().Where(building => CanTarget(rule, building)).ToArray();
        int defense = Protection(district, rule.Protection, at);
        int Damage(int score) => Math.Min(Math.Min(rule.MaximumTargets, targets.Length),
            (Math.Max(0, incident.Threat - score) + 1) / 2);
        bool usesSupply = rule.Protection == ProtectionKind.Army && district.Supplies > 0 &&
            district.Facility(BuildingKind.Army) is { Condition: not Condition.Ruined } &&
            Damage(defense + Rules.SupplyBonus) < Damage(defense);
        if (usesSupply)
            defense += Rules.SupplyBonus;
        return (new(defense, Damage(defense), usesSupply), targets);
    }

    public static IncidentForecast Forecast(GameState state, IncidentData incident, DateTimeOffset at) =>
        Evaluate(state.District(incident.DistrictId)!, incident, at).Forecast;

    private static void Resolve(ChangeSet changes, IncidentData incident, DateTimeOffset at)
    {
        GameState state = changes.State;
        DistrictData district = state.District(incident.DistrictId)!;
        (IncidentForecast forecast, BuildingData[] targets) = Evaluate(district, incident, at);
        incident.Status = targets.Length == 0 ? IncidentStatus.Skipped : IncidentStatus.Resolved;
        incident.DefensePoints = forecast.DefensePoints;
        incident.UsedSupply = forecast.UsesSupply;
        if (forecast.UsesSupply)
            district.Supplies--;
        foreach (BuildingData building in targets.Take(forecast.DamagedCount))
        {
            building.Condition = building.Condition == Condition.Intact ? Condition.Damaged : Condition.Ruined;
            incident.Damaged.Add(building.Id);
        }
        state.LastIncident = incident;
        state.Pending = null;
        SetNextNotice(state, at, 120);
        changes.Record("incident_finished", at, incident.ToView());
        ReconcileDistrict(changes, district, at);
    }
}
