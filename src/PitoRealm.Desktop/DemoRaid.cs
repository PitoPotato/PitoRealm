using System.Diagnostics;
using PitoRealm.Core;

namespace PitoRealm.Desktop;

internal enum DemoRaidStage { Approach, Impact, Damage }

internal readonly record struct DemoRaidCue(int DistrictId, string BuildingId, DemoRaidStage Stage);
internal sealed record DemoRaidFrame(CitySnapshot City, DemoRaidCue Cue, string Message);

/// <summary>Projects a temporary defense drill over the latest demo snapshot.</summary>
internal sealed class DemoRaid
{
    private static readonly TimeSpan ApproachTime = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan ImpactTime = ApproachTime + TimeSpan.FromSeconds(2);
    private readonly Target target;
    private readonly long startedAt = Stopwatch.GetTimestamp();

    private DemoRaid(Target target) => this.target = target;

    public static DemoRaid? Start(CitySnapshot city) =>
        FindTarget(city) is { } available ? new(available) : null;

    public static int? SuggestedDistrict(CitySnapshot city) => FindTarget(city)?.DistrictId;

    public DemoRaidFrame? Project(CitySnapshot city)
    {
        DistrictView district = city.Districts[target.DistrictId - 1];
        BuildingView? facility = district.Buildings.FirstOrDefault(building => building.Id == target.BuildingId);
        if (facility is null || !CanHit(district, facility, target.Item, out Condition damage, out int remaining))
            return null;

        TimeSpan elapsed = Stopwatch.GetElapsedTime(startedAt);
        if (elapsed < ApproachTime)
        {
            int seconds = (int)Math.Ceiling((ApproachTime - elapsed).TotalSeconds);
            return new(city, new(district.Id, facility.Id, DemoRaidStage.Approach),
                $"K{district.Id} · Robots approaching · {seconds} sec remaining.");
        }

        DistrictView affected = district with
        {
            ArmyPoints = remaining,
            Buildings = district.Buildings.Select(building => building.Id == facility.Id
                ? building with { Condition = damage, Operational = remaining > 0 }
                : building).ToArray()
        };
        CitySnapshot projected = city with
        {
            Districts = city.Districts.Select(view => view.Id == affected.Id ? affected : view).ToArray()
        };
        DemoRaidStage stage = elapsed < ImpactTime ? DemoRaidStage.Impact : DemoRaidStage.Damage;
        string facilityName = target.Item.Id == "guard_barracks" ? "Barracks" : target.Item.Name;
        string damageText = damage == Condition.Ruined ? "ruined" : "damaged";
        return new(projected, new(district.Id, facility.Id, stage),
            $"K{district.Id} · {facilityName} {damageText} · Military {district.ArmyPoints} → {remaining} points.");
    }

    private static Target? FindTarget(CitySnapshot city)
    {
        foreach (DistrictView district in city.Districts.OrderByDescending(view => view.ArmyPoints).ThenByDescending(view => view.Id))
        {
            if (district.Status != DistrictStatus.Active || district.ArmyPoints == 0)
                continue;
            foreach (BuildingView building in district.Buildings)
            {
                if (Text.Item(building.CatalogId) is { Kind: BuildingKind.Army } item &&
                    CanHit(district, building, item, out _, out _))
                    return new(district.Id, building.Id, item);
            }
        }
        return null;
    }

    private static bool CanHit(DistrictView district, BuildingView building, CatalogItem item,
        out Condition damage, out int remaining)
    {
        damage = building.Condition == Condition.Intact ? Condition.Damaged : Condition.Ruined;
        remaining = Rules.ProtectionPoints(item.ServiceLevel, damage, district.HasPower && district.HasWater);
        return district.Status == DistrictStatus.Active && building.CatalogId == item.Id &&
            building.Operational && remaining < district.ArmyPoints;
    }

    private sealed record Target(int DistrictId, string BuildingId, CatalogItem Item);
}
