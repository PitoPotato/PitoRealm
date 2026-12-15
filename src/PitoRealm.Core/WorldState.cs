namespace PitoRealm.Core;

internal sealed class WorldData
{
    public Era Era { get; set; }
    public int OwnedPlots { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public int Population => Residents.Count;
    [System.Text.Json.Serialization.JsonPropertyName("population")]
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? LegacyPopulation { get; set; }
    public List<ResidentData> Residents { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore]
    public bool LegacyUtilities { get; set; }
    public FoodData? Food { get; set; }
    public List<OwnedVehicle> Vehicles { get; set; } = [];
    public List<string> DisplayOrder { get; set; } = [];
    public long NoticeAfterMinutes { get; set; }
    public int NextResidentId { get; set; } = 1;
    public int CivilianLosses { get; set; }
    public int DamagedVehicles { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("energyUnitTicks")]
    public long UtilityUnitTicks { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("energyAccountedAt")]
    public DateTimeOffset? UtilityAccountedAt { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool DrillUtilitiesCut { get; set; }
    public Dictionary<Era, int> DefenseKits { get; set; } = [];
    public DateTimeOffset? RiotAllowedAt { get; set; }
    public WorldEventData? Event { get; set; }
    public WorldEventData? LastEvent { get; set; }
}

internal sealed record ResidentData(int Id, string KindId);

internal sealed class WorldEventData
{
    public const int CurrentTimingRevision = 2;
    public string RuleId { get; set; } = "";
    public int TimingRevision { get; set; }
    public DateTimeOffset WarnedAt { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    public int Tick { get; set; }
    public bool Drill { get; set; }
    public bool Started { get; set; }
    public int CivilianLosses { get; set; }
    public int VehiclesHit { get; set; }
    public int SupplyBonus { get; set; }
    public List<string> BuildingsHit { get; set; } = [];
    public Dictionary<string, int> LastStructureHits { get; set; } = [];
    public Dictionary<string, int> FirstStructureThreats { get; set; } = [];
    public List<WorldUnitData> Units { get; set; } = [];

    [System.Text.Json.Serialization.JsonIgnore]
    public WorldEventTiming Timing => Drill ? WorldRules.DrillTiming(WorldRules.EventItems[RuleId].Timing)
        : WorldRules.EventItems[RuleId].Timing;

    [System.Text.Json.Serialization.JsonIgnore]
    public DateTimeOffset NextStepAt => StartsAt + (Tick + 1) * Timing.Step;

    [System.Text.Json.Serialization.JsonIgnore]
    public DateTimeOffset FirstDamageAt => StartsAt + Timing.DamageDelay;

    [System.Text.Json.Serialization.JsonIgnore]
    public DateTimeOffset RetreatAt => StartsAt + Timing.Duration;

    public WorldEventView View(DateTimeOffset now)
    {
        WorldEventRule rule = WorldRules.EventItems[RuleId];
        return new(rule.Id, rule.Name, rule.Kind, rule.Severity,
            EndsAt.HasValue ? WorldEventStage.Resolved : Started ? WorldEventStage.Active : WorldEventStage.Warning,
            WarnedAt, StartsAt, EndsAt, Drill, Tick, CivilianLosses, BuildingsHit.Count, VehiclesHit,
            Units.Count(unit => unit.Team == WorldTeam.Hostile && unit.Health == 0),
            Array.AsReadOnly(Units.Select(unit => unit.View()).ToArray()), Timing, now,
            Started && !EndsAt.HasValue ? NextStepAt : null, FirstDamageAt, RetreatAt);
    }
}

internal enum WorldTeam { Civilian, Defender, Hostile, Road }

internal sealed class WorldUnitData
{
    public int Id { get; set; }
    public WorldUnitKind Kind { get; set; }
    public WorldTeam Team { get; set; }
    public int Position { get; set; }
    public int PreviousPosition { get; set; }
    public int Health { get; set; }
    public bool FacingRight { get; set; } = true;
    public int Strength { get; set; }
    public int? ResidentId { get; set; }
    public string? ResidentKindId { get; set; }
    public int? TransportId { get; set; }
    public int? DeployedAtTick { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? FellAtTick { get; set; }
    public int Destination { get; set; }
    public string? BuildingId { get; set; }
    public string? TargetBuildingId { get; set; }
    public bool HasReachedRiotHome { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public bool? RiotsAgainstVehicles { get; set; }
    public bool HasVandalized { get; set; }
    public int? TargetPosition { get; set; }
    public WorldUnitAction Action { get; set; }

    public WorldUnitView View() => new(Id, Kind, Action, Position, PreviousPosition, Health, TargetPosition,
        Team == WorldTeam.Hostile, TargetBuildingId, FacingRight)
    { ResidentId = ResidentId, ResidentKindId = ResidentKindId };
}
