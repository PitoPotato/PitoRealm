namespace PitoRealm.Core;

internal readonly record struct UtilityFlow(int Demand, int AvailableProduction, int LocalSupply)
{
    public int Draw => Demand - LocalSupply;
}

internal static class WorldUtilities
{
    // Fixed point: one reserve unit is one hour's worth of ticks, so consumption is exact across time steps.
    public static long Pack(Era era) => WorldRules.UtilityPackUnits(era) * TimeSpan.TicksPerHour;

    public static UtilityFlow Flow(DistrictData city, Era era, bool legacy = false)
    {
        int demand = 0, available = 0;
        foreach (BuildingData building in city.Buildings)
        {
            CatalogItem item = building.Item;
            demand += WorldRules.UtilityDemand(item, era, building.Condition);
            int output = WorldRules.UtilityProduction(item, era, building.Condition);
            if (legacy && output > 0)
            {
                int old = item.Id switch
                {
                    "camp_woodpile" => 8, "stone_woodcamp" => 14, "bronze_charcoal_kiln" => 22, "medieval_oil_press" => 30,
                    "industrial_plant" => 56, "modern_grid" => 96, "future_reactor" => 168, _ => 0
                };
                output = building.Condition switch { Condition.Damaged => old * 3 / 4, Condition.Severe => old / 3, _ => old };
            }
            available += output;
        }
        int localLimit = era < Era.Industrial ? demand : Math.Min(demand, WorldRules.LocalBaseLoadPerHour +
            Math.Max(0, demand - WorldRules.LocalBaseLoadPerHour) * (legacy ? 75 : WorldRules.LocalAdditionalLoadPercent) / 100);
        return new(demand, available, Math.Min(available, localLimit));
    }

    public static DateTimeOffset? Deadline(WorldData world, UtilityFlow flow)
    {
        if (flow.Draw == 0 || world.UtilityUnitTicks == 0 || world.UtilityAccountedAt is not { } accounted)
            return null;
        return accounted.AddTicks((world.UtilityUnitTicks + flow.Draw - 1) / flow.Draw);
    }

    public static long StockAt(WorldData world, UtilityFlow flow, DateTimeOffset at)
    {
        if (world.UtilityAccountedAt is not { } accounted || flow.Draw == 0)
            return world.UtilityUnitTicks;
        long elapsed = Math.Max(0, (at - accounted).Ticks);
        return elapsed > world.UtilityUnitTicks / flow.Draw ? 0 : world.UtilityUnitTicks - elapsed * flow.Draw;
    }

    public static void Account(WorldData world, DistrictData city, DateTimeOffset at)
    {
        world.UtilityUnitTicks = StockAt(world, Flow(city, world.Era, world.LegacyUtilities), at);
        world.UtilityAccountedAt = at;
    }

    public static void ConvertTimedReserve(WorldData world, DistrictData city, DateTimeOffset at, bool legacy = false)
    {
        int draw = Flow(city, world.Era, legacy).Draw;
        long reserve = city.ReserveAt(at);
        world.UtilityUnitTicks = draw == 0
            ? reserve * (legacy ? LegacyPack(world.Era) : WorldRules.UtilityPackUnits(world.Era)) / (long)Rules.Pack.TotalHours
            : reserve * draw;
        world.UtilityAccountedAt = at;
        city.ReserveUntil = null;
    }

    private static int LegacyPack(Era era) => era switch
    {
        Era.Primitive or Era.Stone => 720, Era.Medieval => 1800, _ => 1440
    };

    public static void FinishMigration(WorldData world, DistrictData city, DateTimeOffset at)
    {
        Account(world, city, at);
        world.UtilityUnitTicks = (long)((decimal)world.UtilityUnitTicks * WorldRules.UtilityPackUnits(world.Era) / LegacyPack(world.Era));
        world.LegacyUtilities = false;
    }

    public static void AdvanceEra(WorldData world, Era next)
    {
        // Preserve how many packs the existing stock is worth when the market changes resources.
        world.UtilityUnitTicks = world.UtilityUnitTicks * WorldRules.UtilityPackUnits(next) / WorldRules.UtilityPackUnits(world.Era);
        world.Era = next;
    }
}
