namespace PitoRealm.Core;

public sealed record EraGoal(int Hours, int Plots, int Population, int Shelter, int LocalPercent, int ReserveHours = 72);
public sealed record AdvancementView(EraGoal Target, long StudyMinutes, int Plots, int Population, int Capacity,
    int Shelter, int Demand, int Supply, decimal Stored, int GoldRemaining)
{
    public int Draw => Demand - Supply;
    public bool Ready => StudyMinutes >= Target.Hours * 60 && Plots >= Target.Plots && Population >= Target.Population &&
        Population <= Capacity && Shelter >= Target.Shelter && Supply * 100 >= Demand * Target.LocalPercent &&
        Stored >= Target.ReserveHours * Draw;
}

public static class CityGoals
{
    public static IReadOnlyList<EraGoal> Targets { get; } = Array.AsReadOnly<EraGoal>([
        new(6,4,2,0,60), new(24,9,6,4,70), new(60,15,12,8,75),
        new(120,22,20,12,80), new(230,32,32,24,85), new(366,44,52,40,90)
    ]);

    internal static AdvancementView? View(GameState state, DateTimeOffset now)
    {
        WorldData w = state.World!;
        if (w.Era == Era.Future) return null;
        DistrictData city = WorldCity.City(state);
        UtilityFlow flow = WorldUtilities.Flow(city, w.Era);
        int shelter = city.Buildings.Where(b => b.Condition == Condition.Intact)
            .Sum(b => WorldRules.Profile(b.CatalogId)?.ShelterCapacity ?? 0);
        long gold = 0;
        foreach (EraRule era in WorldRules.Eras.Skip((int)w.Era))
        {
            gold += era.AdvancePrice.Gold;
            // Even a ruined building can be repaired for copper alone.
            foreach (var goal in WorldCity.Requirements(city, era.Era, includeDamaged: true))
                gold += Math.Max(0, goal.Required - goal.Built) * WorldRules.Profile(goal.CatalogId)!.Building.Price.Gold;
        }
        return new(Targets[(int)w.Era], state.CompletedMinutes, w.OwnedPlots, w.Population, WorldCity.ResidentCapacity(city),
            shelter, flow.Demand, flow.LocalSupply, WorldUtilities.StockAt(w, flow, now) / (decimal)TimeSpan.TicksPerHour, (int)gold);
    }
}
