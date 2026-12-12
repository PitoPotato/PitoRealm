namespace PitoRealm.Core;

internal readonly record struct UtilityFlow(int Demand, int AvailableProduction, int LocalSupply)
{
    public int Draw => Demand - LocalSupply;
}

internal static class WorldUtilities
{
    // Fixed point: one reserve unit is one hour's worth of ticks, so consumption is exact across time steps.
    public static long Pack(Era era) => WorldRules.UtilityPackUnits(era) * TimeSpan.TicksPerHour;

    public static UtilityFlow Flow(DistrictData city, Era era)
    {
        int demand = 0, available = 0;
        foreach (BuildingData building in city.Buildings)
        {
            CatalogItem item = building.Item;
            demand += WorldRules.UtilityDemand(item, era, building.Condition);
            available += WorldRules.UtilityProduction(item, era, building.Condition);
        }
        int localLimit = era < Era.Industrial ? demand : Math.Min(demand, WorldRules.LocalBaseLoadPerHour +
            Math.Max(0, demand - WorldRules.LocalBaseLoadPerHour) * WorldRules.LocalAdditionalLoadPercent / 100);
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
        world.UtilityUnitTicks = StockAt(world, Flow(city, world.Era), at);
        world.UtilityAccountedAt = at;
    }

    public static void ConvertTimedReserve(WorldData world, DistrictData city, DateTimeOffset at)
    {
        int draw = Flow(city, world.Era).Draw;
        long reserve = city.ReserveAt(at);
        world.UtilityUnitTicks = draw == 0
            ? reserve * WorldRules.UtilityPackUnits(world.Era) / (long)Rules.Pack.TotalHours
            : reserve * draw;
        world.UtilityAccountedAt = at;
        city.ReserveUntil = null;
    }

    public static void AdvanceEra(WorldData world, Era next)
    {
        // Preserve how many packs the existing stock is worth when the market changes resources.
        world.UtilityUnitTicks = world.UtilityUnitTicks * WorldRules.UtilityPackUnits(next) / WorldRules.UtilityPackUnits(world.Era);
        world.Era = next;
    }
}
