namespace PitoRealm.Core;

public static class Rules
{
    public static int CoinExchangeRate(Currency from, Currency to) => (from, to) switch
    {
        (Currency.Gold, Currency.Silver) => 4,
        (Currency.Silver, Currency.Copper) => 3,
        _ => 0
    };

    public const int Version = 1;
    public const int BaseCapacity = 4;
    public const int MaximumLots = 8;
    public const int SupplyCapacity = 3;
    public const int SupplyBonus = 2;
    public static readonly TimeSpan Pack = TimeSpan.FromHours(72);
    public static readonly TimeSpan MaximumReserve = TimeSpan.FromHours(144);
    public static readonly TimeSpan LowReserve = TimeSpan.FromHours(24);
    public static readonly TimeSpan WarnLead = TimeSpan.FromHours(24);
    public static readonly TimeSpan DamageAfter = TimeSpan.FromHours(48);
    public static readonly TimeSpan RuinAfter = TimeSpan.FromHours(168);

    public static IReadOnlyList<DistrictRule> Districts { get; } = Array.AsReadOnly<DistrictRule>(
        [new(1, 0, new()), new(2, 360, new(4)), new(3, 900, new(7, 1)), new(4, 1800, new(11, 2))]);

    public static IReadOnlyList<IncidentRule> Incidents { get; } = Array.AsReadOnly<IncidentRule>(
    [
        new("LOCAL_VANDAL", "Street Vandalism", ProtectionKind.Police, 2, 35, 1, 1),
        new("OUTER_PROBE", "Stray Robots", ProtectionKind.Army, 3, 35, 1, 2),
        new("LOCAL_BREAK", "Neighborhood Disturbance", ProtectionKind.Police, 4, 15, 3, 1),
        new("OUTER_WAVE", "Rogue Robot Wave", ProtectionKind.Army, 5, 15, 3, 2, true)
    ]);

    public static IReadOnlyList<CatalogItem> Catalog { get; } = Array.AsReadOnly<CatalogItem>(
    [
        new("home_tin_shack", "Tin-Roof Shack", new(1), BuildingKind.Housing, 1, 1, 1, 30),
        new("home_plank_hut", "Plank Hut", new(1), BuildingKind.Housing, 1, 1, 1, 30),
        new("home_extended_wood", "Extended Wooden House", new(2), BuildingKind.Housing, 1, 1, 2, 60),
        new("home_alley_clump", "Alley Homes", new(3), BuildingKind.Housing, 2, 2, 4, 90),
        new("street_tree", "Tree and Bench", new(1), BuildingKind.Decor, 1, 0, 0, 30),
        new("street_lamps", "Streetlights", new(2), BuildingKind.Decor, 1, 0, 0, 60),
        new("market_rooftops", "Tin Roof Market", new(10), BuildingKind.Civic, 2, 1, 0, 300,
            LimitScope.District, RequiresResidents: true),
        new("home_brick", "Old Brick House", new(Silver: 1), BuildingKind.Housing, 1, 2, 3, 60),
        new("home_old_midrise", "Old Apartment Block", new(Silver: 2), BuildingKind.Housing, 2, 2, 5, 120),
        new("home_rowhouses", "Row Houses", new(Silver: 3), BuildingKind.Housing, 2, 2, 6, 180),
        new("utility_substation", "Capacity Substation", new(Silver: 3), BuildingKind.Capacity, 0, 0, 0, 180,
            LimitScope.District, ServiceLevel: 6),
        new("utility_grid_upgrade", "Utility Grid Upgrade", new(Silver: 5), BuildingKind.Capacity, 0, 0, 0, 360,
            LimitScope.District, Upgrades: "utility_substation", ServiceLevel: 8),
        new("civic_central_station", "Central Station", new(Silver: 10), BuildingKind.Civic, 3, 2, 0, 600, LimitScope.City),
        new("tower_residential", "Residential Tower", new(Gold: 1), BuildingKind.Housing, 2, 3, 10, 180),
        new("tower_garden", "Garden Tower", new(Gold: 2), BuildingKind.Housing, 2, 3, 11, 360, LimitScope.District),
        new("tower_clock", "Clock Tower", new(Gold: 3), BuildingKind.Housing, 2, 3, 12, 540, LimitScope.City),
        new("tower_twin", "Twin Towers", new(Gold: 5), BuildingKind.Housing, 3, 4, 16, 900, LimitScope.City),
        new("tower_crown", "Crown Tower", new(Gold: 7), BuildingKind.Housing, 3, 4, 18, 1260, LimitScope.City),
        new("landmark_dawn", "Dawn Tower", new(Gold: 10), BuildingKind.Civic, 4, 4, 0, 1800, LimitScope.City),
        new("police_post", "Police Station", new(Silver: 1), BuildingKind.Police, 0, 0, 0, 360,
            LimitScope.District, MinimumDistrict: 2, ServiceLevel: 2),
        new("police_hq", "Police HQ Upgrade", new(Silver: 3), BuildingKind.Police, 0, 0, 0, 360,
            LimitScope.District, MinimumDistrict: 2, Upgrades: "police_post", ServiceLevel: 4),
        new("guard_outpost", "Military Outpost", new(Silver: 1), BuildingKind.Army, 0, 0, 0, 360,
            LimitScope.District, MinimumDistrict: 2, ServiceLevel: 1),
        new("guard_barracks", "Barracks Upgrade", new(Silver: 2), BuildingKind.Army, 0, 0, 0, 360,
            LimitScope.District, MinimumDistrict: 2, Upgrades: "guard_outpost", ServiceLevel: 3),
        new("basic_power", "Power Supply", new(Silver: 1), BuildingKind.Power, 0, 0, 0, 0, Purchasable: false),
        new("basic_water", "Water Supply", new(Silver: 1), BuildingKind.Water, 0, 0, 0, 0, Purchasable: false)
    ]);

    internal static readonly IReadOnlyDictionary<string, CatalogItem> Items =
        Catalog.ToDictionary(item => item.Id, StringComparer.Ordinal);

    public static Currency? RewardFor(int minutes) => minutes switch
    {
        30 => Currency.Copper,
        60 => Currency.Silver,
        180 => Currency.Gold,
        _ => null
    };

    public const int MinimumFocusMinutes = 1;

    /// <summary>A session saved with less study than this is discarded instead of entering the history.</summary>
    public const long MinimumSavedStudyTicks = TimeSpan.TicksPerMinute;
    public const int MaximumFocusMinutes = 12 * 60;

    public static Coins FocusEarnings(long minutes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minutes);
        return new(minutes % 60 / 30, minutes % 180 / 60, minutes / 180);
    }

    public static int ProtectionPoints(int serviceLevel, Condition condition, bool hasUtilities) =>
        condition == Condition.Ruined ? 0
            : Math.Max(0, serviceLevel - (condition == Condition.Damaged || !hasUtilities ? 1 : 0));

    internal static int LotsAt(int districtId, long minutes)
    {
        int threshold = Districts[districtId - 1].RequiredMinutes;
        return minutes < threshold ? 0 : (int)Math.Min(MaximumLots, 2 + (minutes - threshold) / 30);
    }

    public static Coins RepairPrice(CatalogItem item, Condition condition) => condition switch
    {
        Condition.Intact => new(),
        Condition.Damaged => new(1),
        Condition.Ruined when item.Price.Gold > 0 => new(2, 1),
        Condition.Ruined when item.Price.Silver > 0 => new(Silver: 1),
        Condition.Ruined => new(2),
        _ => throw new ArgumentOutOfRangeException(nameof(condition))
    };
}
