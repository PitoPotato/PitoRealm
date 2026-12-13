namespace PitoRealm.Core;

public sealed record BuyFoodPack(int Quantity, Era? ExpectedEra = null) : GameCommand;
public sealed record FoodRule(Era Era, string FarmId, string Farm, int FarmCost, string StoreId, string Store, int StoreCost)
{
    public int Output => 6 << (int)Era;
    public int Pack => 288 << (int)Era;
    public int Capacity => Pack * 3;
    public decimal Rations => 1m + (int)Era * 0.2m;
}

public static class FoodRules
{
    public static readonly TimeSpan Rescue = TimeSpan.FromHours(5);
    public static IReadOnlyList<FoodRule> Eras { get; } = Array.AsReadOnly<FoodRule>([
        new(Era.Primitive,"camp_forage","Gathering patch",2,"camp_basket","Wicker basket",1),
        new(Era.Stone,"stone_garden","Vegetable garden",3,"stone_cellar","Stone cellar",2),
        new(Era.Bronze,"bronze_paddy","Rice paddy",4,"bronze_jars","Clay jar store",2),
        new(Era.Medieval,"medieval_farm","Farmstead",5,"medieval_granary","Grain barn",3),
        new(Era.Industrial,"industrial_farm","Mechanized farm",6,"industrial_silo","Steel silo",4),
        new(Era.Modern,"modern_greenhouse","Greenhouse",8,"modern_cold_store","Cold storage",5),
        new(Era.Future,"future_farm","Vertical farm",10,"future_vault","Vacuum vault",6)
    ]);
    public static FoodRule For(Era era) => Eras[(int)era];
    internal static IEnumerable<WorldCatalogItem> Buildings()
    {
        foreach (FoodRule rule in Eras)
        {
            yield return new(rule.Era, new(rule.FarmId, rule.Farm, new(rule.FarmCost), BuildingKind.Farm, 1, 0, 0, 0), BuildingArt.Farm);
            yield return new(rule.Era, new(rule.StoreId, rule.Store, new(rule.StoreCost), BuildingKind.Pantry, 1, 0, 0, 0), BuildingArt.Pantry);
        }
    }
    public static int Yield(CatalogItem item, Condition condition = Condition.Intact)
    {
        if (item.Kind is not (BuildingKind.Farm or BuildingKind.Pantry)) return 0;
        FoodRule rule = For(WorldRules.Profile(item.Id)!.Era);
        int full = item.Kind == BuildingKind.Farm ? rule.Output : rule.Capacity;
        return condition switch { Condition.Intact => full, Condition.Damaged => full * 3 / 4, Condition.Severe => full / 3, _ => 0 };
    }
}

public sealed record FoodView(decimal Stored, int Capacity, int Pack, decimal Demand, int Potential, int Population,
    bool GrantUsed, long RescueTicks, int Losses, int Rounds, DateTimeOffset StartedAt, int InitialGrant, bool Counting)
{
    public int Production => Population == 0 ? 0 : Potential;
    public decimal Draw => Demand - Production;
    public decimal Warehouse => Math.Min(Stored, Capacity);
    public decimal Direct => Math.Min(Pack, Math.Max(0, Stored - Capacity));
    public decimal Overflow => Math.Max(0, Stored - Capacity - Pack);
    public int MaxPacks => Math.Clamp((int)decimal.Floor((Capacity + Pack - Stored) / Pack), 0, 4);
    public decimal Gift => GrantUsed ? 0 : Math.Clamp(Capacity + Pack - Stored, 0, Pack);
    public int RecruitLimit(Era era) => Math.Max(0, (int)decimal.Floor((Stored + Gift + Potential - Demand) / FoodRules.For(era).Rations));
    public decimal? HoursLeft => Draw <= 0 ? null : Stored / Draw;
    public bool Hungry => Draw > 0 && Stored <= 0;
    public int AtRisk => Hungry ? (Population + 9) / 10 : 0;
    public decimal MinimumRescue => Math.Max(0, Draw - Stored);
    public TimeSpan Remaining => TimeSpan.FromTicks(Math.Max(0, FoodRules.Rescue.Ticks - RescueTicks));

    internal FoodView Project(TimeSpan elapsed, TimeSpan awake)
    {
        decimal change = Draw * elapsed.Ticks / TimeSpan.TicksPerHour;
        decimal stored = Math.Clamp(Stored - change, 0, Math.Max(Stored, Capacity));
        long ticks = RescueTicks;
        if (Counting && Draw > 0 && stored == 0)
        {
            decimal covered = decimal.Ceiling(Stored * TimeSpan.TicksPerHour / Draw);
            ticks += (long)Math.Max(0, Math.Min(awake.Ticks, elapsed.Ticks) - covered);
        }
        return this with { Stored = stored, RescueTicks = Math.Min(ticks, FoodRules.Rescue.Ticks) };
    }
}

internal sealed class FoodData
{
    // One tenth of a ration per hour consumes exactly one unit per tick.
    public long Units { get; set; }
    public DateTimeOffset At { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public int InitialGrant { get; set; }
    public bool GrantUsed { get; set; }
    public long HungryTicks { get; set; }
    public int Rounds { get; set; }
    public int Losses { get; set; }
}

internal static class WorldFood
{
    private const long Scale = 10L * TimeSpan.TicksPerHour;
    private static readonly Dictionary<string, Era> Origins = WorldRules.ResidentKinds.ToDictionary(k => k.Id, k => k.Era);
    private static Era Origin(ResidentData person) => Origins.GetValueOrDefault(person.KindId);
    public static FoodView View(DistrictData city, WorldData world)
    {
        FoodData food = world.Food!;
        int farm = 0, store = 0;
        foreach (var building in city.Buildings)
        {
            if (building.Item.Kind == BuildingKind.Farm) farm += FoodRules.Yield(building.Item, building.Condition);
            if (building.Item.Kind == BuildingKind.Pantry) store += FoodRules.Yield(building.Item, building.Condition);
        }
        int demand = world.Residents.Sum(person => 10 + 2 * (int)Origin(person));
        return new(food.Units / (decimal)Scale, store, FoodRules.For(world.Era).Pack, demand / 10m, farm,
            world.Population, food.GrantUsed, food.HungryTicks, food.Losses, food.Rounds, food.StartedAt, food.InitialGrant, false);
    }

    public static void Initialize(ChangeSet changes, DateTimeOffset at)
    {
        WorldData world = changes.State.World!;
        int grant = world.Population > 0 ? FoodRules.For(world.Era).Pack : 0;
        world.Food = new() { At = at, StartedAt = at, InitialGrant = grant, Units = grant * Scale, GrantUsed = grant > 0 };
        changes.State.RulesVersion = WorldRules.Version;
        changes.Record("food_started", at, new { grant, world.Population });
    }

    public static void FirstRecruit(WorldData world, FoodView view)
    {
        var food = world.Food!;
        if (food.GrantUsed) return;
        food.Units += Math.Clamp((view.Capacity + view.Pack) * Scale - food.Units, 0, view.Pack * Scale);
        food.GrantUsed = true;
    }

    public static CommandResult Buy(ChangeSet changes, BuyFoodPack order, DateTimeOffset at)
    {
        var w = changes.State.World!;
        if (order.Quantity is < 1 or > 4) return CommandResult.Error("invalid_amount");
        if (order.ExpectedEra != w.Era) return CommandResult.Error("food_quote_changed");
        var view = View(WorldCity.City(changes.State), w);
        if (order.Quantity > view.MaxPacks) return CommandResult.Error("food_storage_limit");
        if (changes.State.Wallet.Copper < order.Quantity) return CommandResult.Error("insufficient_coins");
        int rations = order.Quantity * view.Pack;
        w.Food!.Units += rations * Scale;
        changes.Record("food_bought", at, new { order.Quantity, w.Era, rations }, new(-order.Quantity));
        return CommandResult.Ok();
    }

    // Called before each simulation boundary. The stock clock is UTC. The rescue clock
    // is bounded by a verified, unlocked interval supplied only by the owning engine.
    public static bool Settle(GameState state, DateTimeOffset until, DateTimeOffset? activeFrom,
        DateTimeOffset? activeUntil, Action<string,DateTimeOffset,object>? report)
    {
        WorldData w = state.World!;
        if (w.Food is not { } food || until < food.At) return false;
        DistrictData city = WorldCity.City(state);
        long prior = food.HungryTicks;
        int rounds = food.Rounds;
        DateTimeOffset cursor = food.At;
        food.At = until;
        while (true)
        {
            var view = View(city, w);
            int deficit = (int)(view.Draw * 10);
            long elapsed = (until - cursor).Ticks;
            if (deficit <= 0)
            {
                food.HungryTicks = 0;
                long space = Math.Max(0, view.Capacity * Scale - food.Units);
                food.Units += (long)Math.Min(space, -(decimal)deficit * elapsed);
                break;
            }
            if (food.Units >= deficit * TimeSpan.TicksPerHour) food.HungryTicks = 0;
            long supplied = Math.Min(elapsed, (food.Units + deficit - 1) / deficit);
            food.Units = Math.Max(0, food.Units - supplied * deficit);
            cursor = cursor.AddTicks(supplied);
            if (activeFrom is not { } from || activeUntil is not { } end) break;
            if (cursor < from) cursor = from;
            if (end > until) end = until;
            if (cursor >= end) break;
            long remaining = FoodRules.Rescue.Ticks - food.HungryTicks;
            if ((end - cursor).Ticks < remaining)
            {
                food.HungryTicks += (end - cursor).Ticks;
                break;
            }
            cursor = cursor.AddTicks(remaining);
            food.HungryTicks = 0;
            int lost = (w.Population + 9) / 10;
            RemoveResidents(w, lost, food.Rounds++);
            food.Losses += lost;
            var after = View(city, w);
            report?.Invoke("food_shortage_loss", cursor, new { lost, w.Population, after.Demand, food.Rounds,
                nextHours = after.Hungry ? 5 : 0 });
        }
        return prior != food.HungryTicks || rounds != food.Rounds;
    }

    private static void RemoveResidents(WorldData w, int count, int round)
    {
        int population = w.Population;
        var groups = w.Residents.GroupBy(Origin).Select(g => new {
            People = g.OrderBy(p => p.Id).ToArray(), Era = g.Key,
            Whole = g.Count() * count / population, Remainder = g.Count() * count % population
        }).OrderByDescending(g => g.Remainder).ThenBy(g => g.Era).ToArray();
        int extras = count - groups.Sum(g => g.Whole);
        var ids = new HashSet<int>();
        foreach (var group in groups)
            for (int j = 0, n = group.Whole + (extras-- > 0 ? 1 : 0); j < n; j++)
                ids.Add(group.People[(j + round) % group.People.Length].Id);
        w.Residents.RemoveAll(r => ids.Contains(r.Id));
        foreach (int id in ids) GarageRules.Release(w, id);
        w.Event?.Units.RemoveAll(unit => unit.ResidentId is int id && ids.Contains(id));
    }
}
