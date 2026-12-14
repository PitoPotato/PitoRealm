using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

internal abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        Raise(name!);
        return true;
    }

    protected void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

internal static class Collections
{
    /// <summary>Updates rows in place so selection and keyboard focus survive the once-a-second refresh.</summary>
    public static void Sync<TRow, TSource>(ObservableCollection<TRow> rows, IReadOnlyList<TSource> source,
        Func<TRow, TSource, bool> matches, Func<TSource, TRow> create, Action<TRow, TSource> update)
    {
        for (int index = 0; index < source.Count; index++)
        {
            int found = -1;
            for (int search = index; search < rows.Count; search++)
            {
                if (matches(rows[search], source[index]))
                {
                    found = search;
                    break;
                }
            }
            if (found < 0)
            {
                rows.Insert(index, create(source[index]));
                continue;
            }
            if (found != index)
                rows.Move(found, index);
            update(rows[index], source[index]);
        }
        while (rows.Count > source.Count)
            rows.RemoveAt(rows.Count - 1);
    }
}

internal sealed class PanelModel : Observable
{
    private string walletText = "";
    private string minutesText = "";
    private bool autoTopUp;
    private bool focusRunning;
    private string timerText = "";
    private double focusProgress;
    private string focusCaption = "";
    private string lastFocusText = "";
    private bool hasIncident;
    private string incidentText = "";
    private string statusMessage = "";
    private string sceneStatus = "";
    private bool hasMoreHistory;
    private DistrictRow selectedDistrict;
    private DistrictRow? buildDistrict;
    private LotOption? buildLot;
    private CatalogRow? selectedItem;
    private BlueprintRow? selectedBlueprint;
    private string buyText = "Choose a building";
    private string buyIssue = "";
    private bool canBuy;
    private string placeText = "Choose a blueprint";
    private bool canPlace;

    public PanelModel()
    {
        for (int id = 1; id <= Rules.Districts.Count; id++)
            Districts.Add(new DistrictRow(id));
        foreach (CatalogItem item in Rules.Catalog.Where(item => item.Purchasable))
            Catalog.Add(new CatalogRow(item));
        selectedDistrict = Districts[0];
    }

    public CitySnapshot? Snapshot { get; private set; }
    public string? SessionId { get; private set; }
    public ObservableCollection<DistrictRow> Districts { get; } = [];
    public ObservableCollection<DistrictRow> OpenDistricts { get; } = [];
    public ObservableCollection<CatalogRow> Catalog { get; } = [];
    public ObservableCollection<BlueprintRow> Blueprints { get; } = [];
    public ObservableCollection<HistoryRow> History { get; } = [];

    public string WalletText { get => walletText; private set => Set(ref walletText, value); }
    public string MinutesText { get => minutesText; private set => Set(ref minutesText, value); }
    public bool AutoTopUp { get => autoTopUp; private set => Set(ref autoTopUp, value); }
    public string TimerText { get => timerText; private set => Set(ref timerText, value); }
    public double FocusProgress { get => focusProgress; private set => Set(ref focusProgress, value); }
    public string FocusCaption { get => focusCaption; private set => Set(ref focusCaption, value); }
    public bool HasIncident { get => hasIncident; private set => Set(ref hasIncident, value); }
    public string IncidentText { get => incidentText; private set => Set(ref incidentText, value); }
    public string StatusMessage { get => statusMessage; set => Set(ref statusMessage, value); }
    public string SceneStatus { get => sceneStatus; set => Set(ref sceneStatus, value); }
    public bool HasMoreHistory { get => hasMoreHistory; set => Set(ref hasMoreHistory, value); }
    public string BuyText { get => buyText; private set => Set(ref buyText, value); }
    public string BuyIssue { get => buyIssue; private set => Set(ref buyIssue, value); }
    public bool CanBuy { get => canBuy; private set => Set(ref canBuy, value); }
    public string PlaceText { get => placeText; private set => Set(ref placeText, value); }
    public bool CanPlace { get => canPlace; private set => Set(ref canPlace, value); }

    public bool FocusRunning
    {
        get => focusRunning;
        private set
        {
            if (Set(ref focusRunning, value))
                Raise(nameof(FocusIdle));
        }
    }

    public bool FocusIdle => !FocusRunning;

    public string LastFocusText
    {
        get => lastFocusText;
        private set
        {
            if (Set(ref lastFocusText, value))
                Raise(nameof(HasLastFocus));
        }
    }

    public bool HasLastFocus => LastFocusText.Length > 0;

    public DistrictRow SelectedDistrict { get => selectedDistrict; set => Set(ref selectedDistrict, value ?? Districts[0]); }

    public DistrictRow? BuildDistrict
    {
        get => buildDistrict;
        set
        {
            if (!Set(ref buildDistrict, value))
                return;
            SelectBuildLot();
            RefreshActions();
        }
    }

    public LotOption? BuildLot
    {
        get => buildLot;
        set
        {
            if (Set(ref buildLot, value))
                RefreshActions();
        }
    }

    public CatalogRow? SelectedItem
    {
        get => selectedItem;
        set
        {
            if (!Set(ref selectedItem, value))
                return;
            SelectBuildLot();
            RefreshActions();
        }
    }

    public BlueprintRow? SelectedBlueprint
    {
        get => selectedBlueprint;
        set
        {
            if (!Set(ref selectedBlueprint, value))
                return;
            if (value?.Item is { } item)
                SelectBuildLot(item.Lots);
            RefreshActions();
        }
    }

    public void Apply(CitySnapshot city)
    {
        Snapshot = city;
        WalletText = Text.Wallet(city.Wallet);
        MinutesText = MinutesLine(city);
        AutoTopUp = city.AutoTopUp;

        if (city.ActiveFocus is { } focus)
        {
            FocusRunning = true;
            SessionId = focus.Id;
            TimerText = Text.Clock(focus.ClockMilliseconds);
            FocusProgress = focus.IsStopwatch ? 0 : focus.ElapsedMilliseconds / (focus.TargetMinutes * 60_000.0);
            FocusCaption = focus.GuardPaused ? "Paused until you resume studying." : focus.IsStopwatch
                ? "Stopwatch running." : $"{focus.TargetMinutes}-minute countdown running.";
        }
        else
        {
            FocusRunning = false;
            SessionId = null;
        }
        LastFocusText = city.LastFocus switch
        {
            { Status: FocusStatus.Completed } last =>
                $"Last session: studied for {Text.Duration(last.ElapsedMilliseconds)}" +
                (last.RewardCoins == default ? "" : $", earned {Text.Price(last.RewardCoins)}") +
                (last.EndedAt is { } ended ? $" at {Text.When(ended)}." : "."),
            { Status: FocusStatus.Cancelled } last when last.ElapsedMilliseconds < Rules.MinimumSavedStudyTicks / TimeSpan.TicksPerMillisecond =>
                "Last session ended before 1 minute of study, so it was not saved.",
            { Status: FocusStatus.Cancelled } last =>
                $"Last session canceled after {Text.Duration(last.ElapsedMilliseconds)}. No coins earned.",
            { Status: FocusStatus.Interrupted } =>
                "The app closed before the last session ended. No coins earned.",
            _ => ""
        };
        DescribeIncident(city);

        foreach (DistrictView view in city.Districts)
            Districts[view.Id - 1].Apply(view, city);
        Collections.Sync(OpenDistricts, Districts.Where(district => district.Opened).ToList(),
            ReferenceEquals, district => district, (_, _) => { });
        if (BuildDistrict is null || !BuildDistrict.Opened)
            BuildDistrict = OpenDistricts.FirstOrDefault();
        if (BuildLot is not null && BuildDistrict?.LotOptions.Contains(BuildLot) != true)
            BuildLot = null;

        foreach (CatalogRow row in Catalog)
            row.Apply(city);
        Collections.Sync(Blueprints, city.Blueprints, (row, blueprint) => row.Id == blueprint.Id,
            blueprint => new BlueprintRow(blueprint), (row, blueprint) => row.Apply(blueprint));
        RefreshActions();
    }

    private static string MinutesLine(CitySnapshot city)
    {
        string line = $"Studied for {city.CompletedFocusMinutes} min";
        DistrictRule? next = Rules.Districts.FirstOrDefault(rule => rule.RequiredMinutes > city.CompletedFocusMinutes);
        return next is null ? line : $"{line} · K{next.Id} unlocks at {next.RequiredMinutes} min";
    }

    private void DescribeIncident(CitySnapshot city)
    {
        if (city.PendingIncident is { } incident)
        {
            IncidentRule? rule = Rules.Incidents.FirstOrDefault(item => item.Id == incident.RuleId);
            string force = rule?.Protection == ProtectionKind.Army ? "military" : "police";
            string forecast = city.Forecast is { } estimate
                ? $" Defense: {estimate.DefensePoints}. Expected damage: {estimate.DamagedCount}/{incident.TargetIds.Count} targets" +
                  (estimate.UsesSupply ? ", using one supply crate." : ".")
                : "";
            IncidentText = $"Warning: {Text.Incident(incident.RuleId)} in D{incident.DistrictId} at " +
                           $"{Text.When(incident.ResolvesAt)}. Threat level {incident.Threat}. Response: {force}.{forecast}";
            HasIncident = true;
        }
        else if (city.LastIncident is { } last && city.Now - last.ResolvesAt < TimeSpan.FromHours(48))
        {
            IncidentText = last.Status == IncidentStatus.Skipped
                ? $"{Text.Incident(last.RuleId)} in D{last.DistrictId} was averted because no targets remained."
                : $"{Text.Incident(last.RuleId)} in D{last.DistrictId}: {last.DefensePoints} defense points, " +
                  $"{last.DamagedIds.Count} targets damaged" + (last.UsedSupply ? ", one supply crate used." : ".");
            HasIncident = true;
        }
        else
        {
            HasIncident = false;
        }
    }

    private void RefreshActions()
    {
        CatalogRow? item = SelectedItem;
        DistrictRow? district = BuildDistrict;
        bool needsLot = item?.Item.Lots > 0;
        BuyIssue = item is not null && district is not null ? PurchaseIssue(district, item.Item) : "";
        CanBuy = item is not null && district is not null && Snapshot is not null && BuyIssue.Length == 0;
        BuyText = item is null
            ? "Choose a building"
            : $"Buy {item.Name} · {item.PriceText}" + (district is null ? "" : $" in D{district.Id}") +
              (needsLot && BuildLot is not null ? $", lot {BuildLot.Index}" : "");

        BlueprintRow? blueprint = SelectedBlueprint;
        CanPlace = blueprint is { Placed: false, Item: { } plan } && district is not null &&
            BuildLot is { } lot && district.Fits(lot.Index, plan.Lots);
        PlaceText = blueprint is null ? "Choose a blueprint" : $"Rebuild {blueprint.Name} · {blueprint.RebuildText}";
    }

    public void SelectBuildLot() => SelectBuildLot(SelectedItem?.Item.Lots ?? 1);

    private void SelectBuildLot(int size)
    {
        if (size > 0 && BuildDistrict is { } district &&
            (BuildLot is not { } selected || !district.LotOptions.Contains(selected) || !district.Fits(selected.Index, size)))
            BuildLot = district.LotOptions.FirstOrDefault(lot => district.Fits(lot.Index, size));
    }

    private string PurchaseIssue(DistrictRow district, CatalogItem item)
    {
        if (Snapshot is not { } city)
            return "";
        DistrictView view = city.Districts[district.Id - 1];
        if (city.CompletedFocusMinutes < item.RequiredMinutes)
            return $"Study for {item.RequiredMinutes} min to unlock this building.";
        if (district.Id < item.MinimumDistrict)
            return $"This building is available from D{item.MinimumDistrict}.";
        if (item.Lots > 0)
        {
            if (!district.LotOptions.Any(lot => district.Fits(lot.Index, item.Lots)))
                return item.Lots == 1
                    ? $"D{district.Id} has no empty lots. Choose another district or clear a lot in City."
                    : $"D{district.Id} needs {item.Lots} adjacent empty lots. Choose another district or clear more lots.";
            if (BuildLot is not { } lot || !district.Fits(lot.Index, item.Lots))
                return $"Choose a starting lot with {item.Lots} empty lots in a row.";
        }
        if (view.ReservedLoad + item.Load > view.PurchasedCapacity)
            return $"D{district.Id} uses {view.ReservedLoad}/{view.PurchasedCapacity} capacity. " +
                $"This building needs {item.Load} more capacity.";
        if (item.RequiresResidents && view.OccupiedHouseholds == 0)
            return Text.Error("residents_required");
        if (item.Kind == BuildingKind.Housing && view.Status == DistrictStatus.Dormant)
            return Text.Error("district_requires_recovery");
        if (item.Upgrades is { } baseId &&
            !view.Buildings.Any(building => building.CatalogId == baseId && building.Condition == Condition.Intact))
            return $"An intact {Text.ItemName(baseId)} is required to upgrade.";
        if (item.Lots == 0 && item.Upgrades is null &&
            view.Buildings.Any(building => Text.Item(building.CatalogId)?.Kind == item.Kind))
            return Text.Error("facility_slot_occupied");
        if (item.Limit == LimitScope.City && item.Price.Gold > 0 && city.Blueprints.Any(plan => plan.CatalogId == item.Id))
            return Text.Error("blueprint_already_owned");
        if (item.Limit == LimitScope.District && view.Buildings.Any(building => building.CatalogId == item.Id) ||
            item.Limit == LimitScope.City && city.Districts.Any(zone => zone.Buildings.Any(building => building.CatalogId == item.Id)))
            return Text.Error("item_limit");
        return city.Wallet.Covers(item.Price) ? "" : Text.Missing(city.Wallet, item.Price) + ".";
    }
}

internal sealed class DistrictRow(int id) : Observable
{
    private string statusText = "";
    private string detailText = "";
    private bool opened;
    private bool canOpen;
    private bool canPack;
    private bool canResume;
    private bool canSupply;
    private string openText = "";
    private BuildingRow? selectedBuilding;
    private int? selectedMoveLot;

    public int Id { get; } = id;
    public string Title => $"Khu {Id} (K{Id})";
    public ObservableCollection<BuildingRow> Buildings { get; } = [];
    public ObservableCollection<LotOption> LotOptions { get; } = [];
    public ObservableCollection<int> MoveTargets { get; } = [];

    public string StatusText { get => statusText; private set => Set(ref statusText, value); }
    public string DetailText { get => detailText; private set => Set(ref detailText, value); }
    public bool Opened { get => opened; private set => Set(ref opened, value); }
    public bool CanOpen { get => canOpen; private set => Set(ref canOpen, value); }
    public bool CanPack { get => canPack; private set => Set(ref canPack, value); }
    public bool CanResume { get => canResume; private set => Set(ref canResume, value); }
    public bool CanSupply { get => canSupply; private set => Set(ref canSupply, value); }
    public string OpenText { get => openText; private set => Set(ref openText, value); }
    public BuildingRow? SelectedBuilding { get => selectedBuilding; set => Set(ref selectedBuilding, value); }
    public int? SelectedMoveLot { get => selectedMoveLot; set => Set(ref selectedMoveLot, value); }

    public bool Fits(int start, int size) => start >= 0 && start + size <= LotOptions.Count &&
        LotOptions.Skip(start).Take(size).All(option => option.Free);

    public void Apply(DistrictView view, CitySnapshot city)
    {
        Opened = view.Status is not (DistrictStatus.Locked or DistrictStatus.Available);
        string state = Text.Status(view.Status);
        if (view.Status == DistrictStatus.Active && !(view.HasPower && view.HasWater))
            state += " · utilities offline";
        else if (view.LowReserve)
            state += " · low utility reserve";
        if (city.PendingIncident?.DistrictId == Id)
            state += " · incident warning";
        StatusText = state;
        DetailText = Describe(view);
        OpenText = $"Open D{Id} · {Text.Price(view.OpeningPrice)}";
        CanOpen = view.Status == DistrictStatus.Available;
        CanPack = Opened && view.Status != DistrictStatus.Planned;
        CanResume = view.Status == DistrictStatus.Dormant && view.ReserveMilliseconds > 0;
        CanSupply = Id >= 2 && Opened && view.Supplies < Rules.SupplyCapacity;

        Collections.Sync(Buildings, view.Buildings, (row, building) => row.Id == building.Id,
            building => new BuildingRow(building), (row, building) => row.Apply(building));
        var lots = Enumerable.Range(0, view.Lots).Select(lot =>
        {
            BuildingView? standing = view.Buildings.FirstOrDefault(building =>
                building.Lot is { } first && lot >= first && lot < first + building.Lots);
            return (Index: lot, Free: standing is null,
                Label: standing is null ? $"Lot {lot} · empty" : $"Lot {lot} · {Text.ItemName(standing.CatalogId)}");
        }).ToList();
        Collections.Sync(LotOptions, lots, (option, lot) => option.Index == lot.Index,
            lot => new LotOption(lot.Index, lot.Label, lot.Free), (option, lot) => option.Apply(lot.Label, lot.Free));
        Collections.Sync(MoveTargets, lots.Select(lot => lot.Index).ToList(), (a, b) => a == b, lot => lot, (_, _) => { });
    }

    private string Describe(DistrictView view)
    {
        var lines = new List<string>();
        switch (view.Status)
        {
            case DistrictStatus.Locked:
                lines.Add($"Unlocks after {view.RequiredMinutes} min of studying" + (Id > 1 ? $" and opening D{Id - 1}." : "."));
                return string.Join("\n", lines);
            case DistrictStatus.Available:
                lines.Add($"Study requirement met. Opening costs {Text.Price(view.OpeningPrice)} and includes the first utility refill.");
                return string.Join("\n", lines);
            case DistrictStatus.Planned:
                lines.Add(Id == 1
                    ? "The first occupied home starts with 72 hours of utilities."
                    : "Utility service starts with the first home.");
                break;
            default:
                lines.Add($"Power: {(view.HasPower ? "on" : "off")} · Water: {(view.HasWater ? "on" : "off")} · " +
                          $"Reserve: {Text.Duration(view.ReserveMilliseconds)}" +
                          (view.Status == DistrictStatus.Dormant ? " (saved)" : ""));
                if (view.OutageSince is { } since)
                    lines.Add($"Outage since {Text.When(since)}. Homes take damage after 48 hours and become ruins after 168 hours.");
                if (view.Status == DistrictStatus.Dormant)
                    lines.Add("Dormant district: fix utilities, refill or use the saved reserve, then repair or build a home.");
                if (view.Status == DistrictStatus.Recovering)
                    lines.Add("Recovering: repair or build an occupied home within 72 hours.");
                break;
        }
        lines.Add($"Load {view.ReservedLoad}/{view.PurchasedCapacity}" +
                  (view.OperatingCapacity < view.PurchasedCapacity ? $" (substation damaged, operating at {view.OperatingCapacity})" : "") +
                  $" · {view.OccupiedHouseholds} households · {view.Lots}/{Rules.MaximumLots} lots open");
        if (Id >= 2)
            lines.Add($"Police {view.PolicePoints} · Military {view.ArmyPoints} · Supply crates {view.Supplies}/{Rules.SupplyCapacity}");
        return string.Join("\n", lines);
    }

    public override string ToString() => Title;
}

internal sealed class BuildingRow : Observable
{
    private string placeText = "";
    private string conditionText = "";
    private string operationalText = "";
    private string repairText = "";
    private bool canRepair;
    private bool canMove;
    private bool canDemolish;

    public BuildingRow(BuildingView building)
    {
        Id = building.Id;
        Name = Text.ItemName(building.CatalogId);
        Apply(building);
    }

    public string Id { get; }
    public string Name { get; private set; }
    public string PlaceText { get => placeText; private set => Set(ref placeText, value); }
    public string ConditionText { get => conditionText; private set => Set(ref conditionText, value); }
    public string OperationalText { get => operationalText; private set => Set(ref operationalText, value); }
    public string RepairText { get => repairText; private set => Set(ref repairText, value); }
    public bool CanRepair { get => canRepair; private set => Set(ref canRepair, value); }
    public bool CanMove { get => canMove; private set => Set(ref canMove, value); }
    public bool CanDemolish { get => canDemolish; private set => Set(ref canDemolish, value); }

    public void Apply(BuildingView building)
    {
        CatalogItem? item = Text.Item(building.CatalogId);
        if (Name != Text.ItemName(building.CatalogId))
        {
            Name = Text.ItemName(building.CatalogId);
            Raise(nameof(Name));
        }
        PlaceText = building.Lot is { } lot
            ? building.Lots > 1 ? $"Lot {lot}–{lot + building.Lots - 1}" : $"Lot {lot}"
            : "Facility slot";
        ConditionText = Text.ConditionName(building.Condition);
        OperationalText = building.Operational ? "Yes" : "No";
        CanRepair = building.Condition != Condition.Intact && item is not null;
        RepairText = CanRepair ? $"Repair · {Text.Price(Rules.RepairPrice(item!, building.Condition))}" : "Repair";
        CanMove = building.Lot is not null;
        CanDemolish = item?.Purchasable == true;
    }
}

internal sealed class LotOption(int index, string label, bool free) : Observable
{
    private string label = label;
    private bool free = free;

    public int Index { get; } = index;
    public string Label { get => label; private set => Set(ref label, value); }
    public bool Free { get => free; private set => Set(ref free, value); }

    public void Apply(string text, bool isFree)
    {
        Label = text;
        Free = isFree;
    }

    public override string ToString() => Label;
}

internal sealed class CatalogRow : Observable
{
    private string statusText = "";

    public CatalogRow(CatalogItem item)
    {
        Item = item;
        PriceText = (item.Upgrades is not null ? "+" : "") + Text.Price(item.Price);
        SizeText = item.Lots == 0 ? "facility slot" : $"{item.Lots} lots · load {item.Load} · {item.Households} households";
        var needs = new List<string> { $"{item.RequiredMinutes} min" };
        if (item.MinimumDistrict > 1)
            needs.Add($"from D{item.MinimumDistrict}");
        if (item.Limit == LimitScope.District)
            needs.Add("one per district");
        if (item.Limit == LimitScope.City)
            needs.Add("one per city");
        if (item.RequiresResidents)
            needs.Add("requires residents");
        if (item.Upgrades is not null)
            needs.Add($"upgrade from {Text.ItemName(item.Upgrades)}");
        if (item.Price.Gold > 0)
            needs.Add("blueprint included");
        RequirementText = string.Join(" · ", needs);
    }

    public CatalogItem Item { get; }
    public string Name => Item.Name;
    public string PriceText { get; }
    public string SizeText { get; }
    public string RequirementText { get; }
    public string StatusText { get => statusText; private set => Set(ref statusText, value); }

    public void Apply(CitySnapshot city) =>
        StatusText = city.CompletedFocusMinutes < Item.RequiredMinutes ? $"Requires {Item.RequiredMinutes} min of study"
            : !city.Wallet.Covers(Item.Price) ? Text.Missing(city.Wallet, Item.Price)
            : "Affordable";
}

internal sealed class BlueprintRow : Observable
{
    private string stateText = "";
    private bool placed;

    public BlueprintRow(BlueprintView blueprint)
    {
        Id = blueprint.Id;
        Name = Text.ItemName(blueprint.CatalogId);
        Item = Text.Item(blueprint.CatalogId);
        RebuildText = Item is null ? "" : Text.Price(Rules.RepairPrice(Item, Condition.Ruined));
        Apply(blueprint);
    }

    public string Id { get; }
    public CatalogItem? Item { get; }
    public string Name { get; }
    public string RebuildText { get; }
    public string StateText { get => stateText; private set => Set(ref stateText, value); }
    public bool Placed { get => placed; private set => Set(ref placed, value); }

    public void Apply(BlueprintView blueprint)
    {
        Placed = blueprint.PlacedBuildingId is not null;
        StateText = Placed ? "Placed in city" : $"Unplaced · rebuild for {RebuildText}";
    }
}

internal sealed record HistoryRow(long Sequence, string Time, string Label, string Detail, string Delta);
