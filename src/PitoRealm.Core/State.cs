namespace PitoRealm.Core;

internal sealed class GameState
{
    public int RulesVersion { get; set; } = Rules.Version;
    public string Seed { get; set; } = "";
    public Coins Wallet { get; set; }
    public long CompletedMinutes { get; set; }
    public bool AutoTopUp { get; set; }
    public bool StarterGrantUsed { get; set; }
    public DateTimeOffset SimulatedUntil { get; set; }
    public long HistoryVersion { get; set; }
    public StudyProfile? Study { get; set; }
    public StudyBreakSettings? BreakSettings { get; set; }
    public long StudyBreakBankTicks { get; set; }
    public StudyBreakProgress? StudyBreakProgress { get; set; }
    public long NextBuilding { get; set; } = 1;
    public long NextIncident { get; set; } = 1;
    public DateTimeOffset? NextNotice { get; set; }
    public FocusData? Focus { get; set; }
    public FocusData? LastFocus { get; set; }
    public IncidentData? Pending { get; set; }
    public IncidentData? LastIncident { get; set; }
    public List<DistrictData> Districts { get; set; } = [];
    public List<BlueprintData> Blueprints { get; set; } = [];
    public WorldData? World { get; set; }

    public static GameState Create(string seed, DateTimeOffset now) => new()
    {
        Seed = seed,
        SimulatedUntil = now,
        Districts = [DistrictData.Open(1)]
    };

    public DistrictData? District(int id) => Districts.Find(district => district.Id == id);

    public (DistrictData District, BuildingData Building)? Locate(string id)
    {
        foreach (DistrictData district in Districts)
        {
            BuildingData? building = district.Buildings.Find(item => item.Id == id);
            if (building is not null)
                return (district, building);
        }
        return null;
    }
}

internal sealed class DistrictData
{
    public int Id { get; set; }
    public DistrictStatus Status { get; set; } = DistrictStatus.Planned;
    public DateTimeOffset? ReserveUntil { get; set; }
    public long HeldReserveTicks { get; set; }
    public DateTimeOffset? RecoveryUntil { get; set; }
    public DateTimeOffset? OutageSince { get; set; }
    public int OutageStage { get; set; }
    public int Supplies { get; set; }
    public List<BuildingData> Buildings { get; set; } = [];

    public static DistrictData Open(int id) => new()
    {
        Id = id,
        HeldReserveTicks = id == 1 ? 0 : Rules.Pack.Ticks,
        Buildings =
        [
            new() { Id = $"K{id}/basic_power", CatalogId = "basic_power" },
            new() { Id = $"K{id}/basic_water", CatalogId = "basic_water" }
        ]
    };

    public long ReserveAt(DateTimeOffset at) =>
        ReserveUntil is { } deadline ? Math.Max(0, (deadline - at).Ticks) : HeldReserveTicks;

    public BuildingData? Facility(BuildingKind kind) => Buildings.Find(building => building.Item.Kind == kind);
    public bool HasResidents => Buildings.Any(building => building.IsHome && building.Condition != Condition.Ruined);
    public bool HasPower(DateTimeOffset at) => IsSupplied(BuildingKind.Power, at);
    public bool HasWater(DateTimeOffset at) => IsSupplied(BuildingKind.Water, at);
    public bool HasServices(DateTimeOffset at) => HasPower(at) && HasWater(at);
    public bool HasSources => Facility(BuildingKind.Power)?.Condition == Condition.Intact
        && Facility(BuildingKind.Water)?.Condition == Condition.Intact;

    public int ReservedLoad => Buildings.Sum(building => building.Item.Load);
    public int PurchasedCapacity => Facility(BuildingKind.Capacity)?.Item.ServiceLevel ?? Rules.BaseCapacity;
    public int OperatingCapacity => Facility(BuildingKind.Capacity) is { Condition: Condition.Intact } capacity
        ? capacity.Item.ServiceLevel : Rules.BaseCapacity;

    private bool IsSupplied(BuildingKind kind, DateTimeOffset at) =>
        ReserveUntil > at && Facility(kind)?.Condition == Condition.Intact;
}

internal sealed class BuildingData
{
    public string Id { get; set; } = "";
    public string CatalogId { get; set; } = "";
    public int? Lot { get; set; }
    public long Order { get; set; }
    public Condition Condition { get; set; }
    public string? EntitlementId { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public CatalogItem Item => Rules.Items.TryGetValue(CatalogId, out CatalogItem? legacy)
        ? legacy : WorldRules.Items[CatalogId].Building;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsHome => Item.Kind == BuildingKind.Housing;
}

internal sealed class BlueprintData
{
    public string Id { get; set; } = "";
    public string CatalogId { get; set; } = "";
    public string? PlacedBuildingId { get; set; }
}

internal sealed class FocusData
{
    public string Id { get; set; } = "";
    public string? StudySubjectId { get; set; }
    public string? StudyTaskId { get; set; }
    public int Minutes { get; set; }
    public Currency Reward { get; set; }
    public FocusStatus Status { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public long StartedAwakeTicks { get; set; }
    public long ElapsedTicks { get; set; }
    public bool GuardEnabled { get; set; }
    public long? GuardPausedAt { get; set; }
    public long GuardPausedTicks { get; set; }
    public bool PauseWhenAway { get; set; }
    public bool PausedAway { get; set; }
    /// <summary>When study last resumed. An away pause never reaches back before it.</summary>
    public long ActiveSinceAwakeTicks { get; set; }
    public FocusBreakData? Breaks { get; set; }
    public StudySessionSummary? TimerSummary { get; set; }
    /// <summary>Earlier parts of this session, each studied for another subject or task, in order.</summary>
    public List<FocusPart> Parts { get; set; } = [];

    [System.Text.Json.Serialization.JsonIgnore]
    public long? StudyDayTicks { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public long TargetTicks => TimeSpan.FromMinutes(Minutes).Ticks;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsStopwatch => Minutes == 0;

    public long RawElapsedAt(long awakeTicks) =>
        Math.Max(0, (Breaks?.PauseStartedAt ?? GuardPausedAt ?? awakeTicks)
            - StartedAwakeTicks - GuardPausedTicks - (Breaks?.PausedTicks ?? 0) - (Breaks?.WaitedTicks ?? 0));

    public long ElapsedAt(long awakeTicks) => Status != FocusStatus.Running ? ElapsedTicks :
        IsStopwatch ? RawElapsedAt(awakeTicks) : Math.Min(RawElapsedAt(awakeTicks), TargetTicks);

    /// <param name="away">
    /// Set when the pause comes from being away: the pause then starts when the player left, so the idle
    /// minutes never count as study.
    /// </param>
    public bool ObserveGuard(bool blocked, long awakeTicks, TimeSpan? away = null)
    {
        if (blocked == GuardPausedAt.HasValue)
            return false;
        if (blocked)
        {
            long from = awakeTicks - (away?.Ticks ?? 0);
            GuardPausedAt = Math.Clamp(from, Math.Min(awakeTicks, Math.Max(StartedAwakeTicks, ActiveSinceAwakeTicks)), awakeTicks);
            PausedAway = away.HasValue;
        }
        else
        {
            GuardPausedTicks += Math.Max(0, awakeTicks - GuardPausedAt!.Value);
            GuardPausedAt = null;
            PausedAway = false;
            ActiveSinceAwakeTicks = awakeTicks;
        }
        return true;
    }

    public void MarkActive(long awakeTicks) => ActiveSinceAwakeTicks = Math.Max(ActiveSinceAwakeTicks, awakeTicks);

    public FocusView ToView(long awakeTicks)
    {
        long elapsed = ElapsedAt(awakeTicks);
        Coins reward = Status switch
        {
            FocusStatus.Running when !IsStopwatch => Rules.FocusEarnings(Minutes),
            FocusStatus.Running or FocusStatus.Completed => Rules.FocusEarnings(elapsed / TimeSpan.TicksPerMinute),
            _ => default
        };
        return new(Id, Minutes, Status, StartedAt, EndedAt, elapsed / TimeSpan.TicksPerMillisecond,
            IsStopwatch ? 0 : (TargetTicks - elapsed + TimeSpan.TicksPerMillisecond - 1) / TimeSpan.TicksPerMillisecond, Reward)
        {
            IsStopwatch = IsStopwatch,
            GuardEnabled = GuardEnabled,
            GuardPaused = Status == FocusStatus.Running && GuardPausedAt.HasValue,
            PausesWhenAway = PauseWhenAway,
            AwayPaused = Status == FocusStatus.Running && GuardPausedAt.HasValue && PausedAway,
            RewardCoins = reward,
            StudySubjectId = StudySubjectId,
            StudyTaskId = StudyTaskId,
            StudyBreak = Status == FocusStatus.Running ? Breaks?.View(this, awakeTicks, elapsed) : null,
            TimerSummary = TimerSummary
        };
    }
}

internal sealed class FocusPart
{
    public string? StudySubjectId { get; set; }
    public string? StudyTaskId { get; set; }
    public long ElapsedTicks { get; set; }
}

internal sealed class IncidentData
{
    public long Sequence { get; set; }
    public string RuleId { get; set; } = "";
    public int DistrictId { get; set; }
    public DateTimeOffset WarnedAt { get; set; }
    public DateTimeOffset ResolvesAt { get; set; }
    public IncidentStatus Status { get; set; }
    public int Threat { get; set; }
    public List<string> Targets { get; set; } = [];
    public List<string> Damaged { get; set; } = [];
    public bool UsedSupply { get; set; }
    public int DefensePoints { get; set; }

    public IncidentView ToView() => new(Sequence, RuleId, DistrictId, WarnedAt, ResolvesAt, Status, Threat,
        Targets.ToArray(), Damaged.ToArray(), UsedSupply, DefensePoints);
}
