using System.Text.Json;
using System.Text.Json.Serialization;

namespace PitoRealm.Core;

public enum Currency { Copper, Silver, Gold }
public enum FocusStatus { Running, Completed, Cancelled, Interrupted }
public enum DistrictStatus { Locked, Available, Planned, Active, Dormant, Recovering }
public enum Condition { Intact, Damaged, Ruined, Severe, Critical }
public enum BuildingKind { Housing, Civic, Decor, Capacity, Police, Army, Power, Water, Farm, Pantry }
public enum LimitScope { None, District, City }
public enum ProtectionKind { Police, Army }
public enum IncidentStatus { Warned, Resolved, Skipped }

public readonly record struct Coins(long Copper = 0, long Silver = 0, long Gold = 0)
{
    public bool Covers(Coins price) =>
        Copper >= price.Copper && Silver >= price.Silver && Gold >= price.Gold;

    public static Coins operator +(Coins a, Coins b) =>
        new(checked(a.Copper + b.Copper), checked(a.Silver + b.Silver), checked(a.Gold + b.Gold));

    public static Coins operator -(Coins a, Coins b) =>
        new(checked(a.Copper - b.Copper), checked(a.Silver - b.Silver), checked(a.Gold - b.Gold));

    internal static Coins Of(Currency currency, long amount = 1) => currency switch
    {
        Currency.Copper => new(Copper: amount),
        Currency.Silver => new(Silver: amount),
        Currency.Gold => new(Gold: amount),
        _ => throw new ArgumentOutOfRangeException(nameof(currency))
    };
}

public sealed record CatalogItem(string Id, string Name, Coins Price, BuildingKind Kind,
    int Lots, int Load, int Households, int RequiredMinutes, LimitScope Limit = LimitScope.None,
    int MinimumDistrict = 1, string? Upgrades = null, int ServiceLevel = 0,
    bool RequiresResidents = false, bool Purchasable = true);

public sealed record DistrictRule(int Id, int RequiredMinutes, Coins OpeningPrice);

public sealed record IncidentRule(string Id, string Name, ProtectionKind Protection,
    int Threat, int Weight, int MinimumActiveDistricts, int MaximumTargets, bool TargetsUtilities = false);

public sealed record FocusView(string Id, int TargetMinutes, FocusStatus Status,
    DateTimeOffset StartedAt, DateTimeOffset? EndedAt, long ElapsedMilliseconds,
    long RemainingMilliseconds, Currency RewardCurrency)
{
    public bool IsStopwatch { get; init; }
    public bool GuardEnabled { get; init; }
    public bool GuardPaused { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool PausesWhenAway { get; init; }
    /// <summary>The pause comes from no keyboard or mouse input, rather than a watched app.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwayPaused { get; init; }
    public Coins RewardCoins { get; init; } = Coins.Of(RewardCurrency);
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? StudySubjectId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? StudyTaskId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StudyBreakView? StudyBreak { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StudySessionSummary? TimerSummary { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SavedEarly => Status == FocusStatus.Completed && !IsStopwatch && RemainingMilliseconds > 0;
    public long ClockMilliseconds => IsStopwatch ? ElapsedMilliseconds : RemainingMilliseconds;
}

public sealed record BuildingView(string Id, string CatalogId, int? Lot, int Lots, int Load,
    int Households, Condition Condition, bool Operational, string? EntitlementId,
    DateTimeOffset? HighlightUntil = null);

public sealed record DistrictView(int Id, DistrictStatus Status, int RequiredMinutes, Coins OpeningPrice,
    int Lots, int ReservedLoad, int PurchasedCapacity, int OperatingCapacity, int OccupiedHouseholds,
    bool HasPower, bool HasWater, long ReserveMilliseconds, DateTimeOffset? ReserveUntil,
    DateTimeOffset? OutageSince, bool LowReserve, int Supplies, int PolicePoints, int ArmyPoints,
    IReadOnlyList<BuildingView> Buildings);

public sealed record BlueprintView(string Id, string CatalogId, string? PlacedBuildingId);

public sealed record IncidentView(long Sequence, string RuleId, int DistrictId,
    DateTimeOffset WarnedAt, DateTimeOffset ResolvesAt, IncidentStatus Status, int Threat,
    IReadOnlyList<string> TargetIds, IReadOnlyList<string> DamagedIds, bool UsedSupply,
    int DefensePoints);

public sealed record IncidentForecast(int DefensePoints, int DamagedCount, bool UsesSupply);

public sealed record CitySnapshot(DateTimeOffset Now, Coins Wallet, long CompletedFocusMinutes,
    bool AutoTopUp, FocusView? ActiveFocus, FocusView? LastFocus, IReadOnlyList<DistrictView> Districts,
    IReadOnlyList<BlueprintView> Blueprints, DateTimeOffset? NextNoticeAt, IncidentView? PendingIncident,
    IncidentForecast? Forecast, IncidentView? LastIncident, long HistoryVersion, WorldView? World = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public long StudyRevision { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StudyAward? LastStudyAward { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StudyTimerProgress? StudyTimer { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StudyBreakSettings? BreakSettings { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public long StudyBreakBankMilliseconds { get; init; }
}

public sealed record HistoryEntry(long Sequence, string EventType, DateTimeOffset At,
    Coins Delta, JsonElement Data);

public sealed record CommandResult(bool Success, string Code, string? EntityId = null)
{
    internal static CommandResult Ok(string? id = null) => new(true, "ok", id);
    internal static CommandResult Error(string code) => new(false, code);
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(StartFocus), "startFocus")]
[JsonDerivedType(typeof(CancelFocus), "cancelFocus")]
[JsonDerivedType(typeof(StartStudySession), "startStudySession")]
[JsonDerivedType(typeof(SwitchStudySubject), "switchStudySubject")]
[JsonDerivedType(typeof(ConfigureStudyBreaks), "configureStudyBreaks")]
[JsonDerivedType(typeof(BeginStudyBreak), "beginStudyBreak")]
[JsonDerivedType(typeof(EndStudyBreak), "endStudyBreak")]
[JsonDerivedType(typeof(SaveStudySubject), "saveStudySubject")]
[JsonDerivedType(typeof(SaveStudyTask), "saveStudyTask")]
[JsonDerivedType(typeof(SetStudyTaskDone), "setStudyTaskDone")]
[JsonDerivedType(typeof(SetWeeklyStudyTarget), "setWeeklyStudyTarget")]
[JsonDerivedType(typeof(LogStudy), "logStudy")]
[JsonDerivedType(typeof(UpdateStudyEntry), "updateStudyEntry")]
[JsonDerivedType(typeof(StopFocus), "stopFocus")]
[JsonDerivedType(typeof(SaveFocus), "saveFocus")]
[JsonDerivedType(typeof(ConvertCoins), "convertCoins")]
[JsonDerivedType(typeof(OpenDistrict), "openDistrict")]
[JsonDerivedType(typeof(PurchaseBuilding), "purchaseBuilding")]
[JsonDerivedType(typeof(MoveBuilding), "moveBuilding")]
[JsonDerivedType(typeof(UpgradeBuilding), "upgradeBuilding")]
[JsonDerivedType(typeof(DemolishBuilding), "demolishBuilding")]
[JsonDerivedType(typeof(RepairBuilding), "repairBuilding")]
[JsonDerivedType(typeof(PlaceBlueprint), "placeBlueprint")]
[JsonDerivedType(typeof(BuyUtilityPack), "buyUtilityPack")]
[JsonDerivedType(typeof(ResumeDistrict), "resumeDistrict")]
[JsonDerivedType(typeof(BuySupplies), "buySupplies")]
[JsonDerivedType(typeof(SetAutoTopUp), "setAutoTopUp")]
[JsonDerivedType(typeof(BuyLand), "buyLand")]
[JsonDerivedType(typeof(RecruitResidents), "recruitResidents")]
[JsonDerivedType(typeof(AdvanceEra), "advanceEra")]
[JsonDerivedType(typeof(StartWorldDrill), "startWorldDrill")]
[JsonDerivedType(typeof(EndWorldDrill), "endWorldDrill")]
[JsonDerivedType(typeof(AdvanceWorldDrill), "advanceWorldDrill")]
[JsonDerivedType(typeof(BuyFoodPack), "buyFoodPack")]
[JsonDerivedType(typeof(PurchaseVehicle), "purchaseVehicle")]
[JsonDerivedType(typeof(SetVehicleDisplay), "setVehicleDisplay")]
[JsonDerivedType(typeof(ConfigureVehicle), "configureVehicle")]
[JsonDerivedType(typeof(RepairVehicle), "repairVehicle")]
public abstract record GameCommand;

public sealed record StartFocus(int Minutes) : GameCommand;
public sealed record CancelFocus(string SessionId) : GameCommand;
public sealed record StartStudySession(int? TargetMinutes = null, bool GuardEnabled = false) : GameCommand
{
    /// <summary>Pause the session while the player is away from the keyboard and mouse.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool PauseWhenAway { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StudyBreakSettings? Breaks { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? StudySubjectId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? StudyTaskId { get; init; }
}
/// <summary>
/// Moves the running session to another subject or task. Minutes studied so far stay with the previous one,
/// and the session, its breaks and its reward continue as one.
/// </summary>
public sealed record SwitchStudySubject(string SessionId) : GameCommand
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? StudySubjectId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? StudyTaskId { get; init; }
}
public sealed record StopFocus(string SessionId) : GameCommand;
public sealed record SaveFocus(string SessionId) : GameCommand;
public sealed record ConvertCoins(Currency From, Currency To, long Amount) : GameCommand;
public sealed record OpenDistrict(int DistrictId) : GameCommand;
public sealed record PurchaseBuilding(string CatalogId, int DistrictId, int? Lot = null) : GameCommand;
public sealed record MoveBuilding(string BuildingId, int Lot) : GameCommand;
public sealed record DemolishBuilding(string BuildingId) : GameCommand;
public sealed record RepairBuilding(string BuildingId) : GameCommand;
public sealed record PlaceBlueprint(string EntitlementId, int DistrictId, int Lot) : GameCommand;
public sealed record BuyUtilityPack(int DistrictId) : GameCommand;
public sealed record ResumeDistrict(int DistrictId) : GameCommand;
public sealed record BuySupplies(int DistrictId, int Quantity = 1) : GameCommand;
public sealed record SetAutoTopUp(bool Enabled) : GameCommand;
public sealed record BuyLand(int Plot) : GameCommand;
public sealed record RecruitResidents(int Quantity = 1,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ResidentKindId = null) : GameCommand;
public sealed record AdvanceEra : GameCommand;
public sealed record UpgradeBuilding(string BuildingId, string CatalogId) : GameCommand;
public sealed record StartWorldDrill(string RuleId) : GameCommand;
public sealed record EndWorldDrill : GameCommand;
public enum DrillCheckpoint { Combat, Outcome }
public sealed record AdvanceWorldDrill(DrillCheckpoint Checkpoint) : GameCommand;
public sealed record RepairVehicle : GameCommand;

public interface IGameClock
{
    DateTimeOffset UtcNow { get; }
    TimeSpan AwakeTime { get; }
}

public sealed record EngineOptions(string DatabasePath, string? Seed = null, bool Unified = false, bool EnableDrills = false,
    bool EnableDrillControls = false)
{
    public bool CountHungerTime { get; init; } = true;
    public bool EnableStudyTracking { get; init; }
    public bool ImportStudyHistory { get; init; } = true;

    /// <summary>Points every default save at another folder, so automated tests never touch the player's city.</summary>
    public const string HomeVariable = "PITOREALM_HOME";

    /// <summary>The folder that holds the default saves: <see cref="HomeVariable"/> when set, otherwise %LOCALAPPDATA%\PitoRealm.</summary>
    public static string HomeDirectory => Environment.GetEnvironmentVariable(HomeVariable) is { Length: > 0 } home
        ? Path.GetFullPath(home)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PitoRealm");

    /// <summary>True when <see cref="HomeVariable"/> moves the default saves away from the player's folder.</summary>
    public static bool HasCustomHome => Environment.GetEnvironmentVariable(HomeVariable) is { Length: > 0 };

    public static EngineOptions ForLocalUser() => new(Path.Combine(HomeDirectory, "city.db"), Unified: true);
}
