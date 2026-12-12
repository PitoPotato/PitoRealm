namespace PitoRealm.Core;

internal readonly record struct PowerFlow(int Demand, int AvailableGeneration, int LocalSupply)
{
    public int Draw => Demand - LocalSupply;
}

internal static class WorldPower
{
    // Fixed point: one energy unit is one hour's worth of ticks, so consumption is exact across time steps.
    public const long Pack = WorldRules.EnergyPackUnits * TimeSpan.TicksPerHour;
    public const long Capacity = WorldRules.EnergyStorageUnits * TimeSpan.TicksPerHour;
    private const int ConversionRate = 20;

    public static PowerFlow Flow(DistrictData city)
    {
        int demand = 0, available = 0;
        foreach (BuildingData building in city.Buildings)
        {
            CatalogItem item = building.Item;
            demand += WorldRules.EnergyDemand(item, building.Condition);
            available += WorldRules.EnergyGeneration(item, building.Condition);
        }
        int localLimit = WorldRules.LocalBaseLoadPerHour +
            Math.Max(0, demand - WorldRules.LocalBaseLoadPerHour) * WorldRules.LocalAdditionalLoadPercent / 100;
        return new(demand, available, Math.Min(available, Math.Min(demand, localLimit)));
    }

    public static DateTimeOffset? Deadline(WorldData world, PowerFlow flow)
    {
        if (flow.Draw == 0 || world.EnergyUnitTicks == 0 || world.EnergyAccountedAt is not { } accounted)
            return null;
        return accounted.AddTicks((world.EnergyUnitTicks + flow.Draw - 1) / flow.Draw);
    }

    public static long StockAt(WorldData world, PowerFlow flow, DateTimeOffset at)
    {
        if (world.EnergyAccountedAt is not { } accounted || flow.Draw == 0)
            return world.EnergyUnitTicks;
        long elapsed = Math.Max(0, (at - accounted).Ticks);
        return elapsed > world.EnergyUnitTicks / flow.Draw ? 0 : world.EnergyUnitTicks - elapsed * flow.Draw;
    }

    public static void Account(WorldData world, DistrictData city, DateTimeOffset at)
    {
        if (world.Era < Era.Industrial)
            return;
        world.EnergyUnitTicks = StockAt(world, Flow(city), at);
        world.EnergyAccountedAt = at;
    }

    public static void ConvertTimedReserve(WorldData world, DistrictData city, DateTimeOffset at)
    {
        if (world.Era < Era.Industrial)
            return;
        int draw = Flow(city).Draw;
        world.EnergyUnitTicks = city.ReserveAt(at) * (draw == 0 ? ConversionRate : draw);
        world.EnergyAccountedAt = at;
        city.ReserveUntil = null;
    }
}
