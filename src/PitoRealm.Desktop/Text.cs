using System.Globalization;
using System.Text.Json;
using PitoRealm.Core;

namespace PitoRealm.Desktop;

/// <summary>English wording for values from the engine.</summary>
internal static class Text
{
    private static readonly Dictionary<string, CatalogItem> Items =
        Rules.Catalog.ToDictionary(item => item.Id, StringComparer.Ordinal);

    public static CatalogItem? Item(string catalogId) => Items.GetValueOrDefault(catalogId) ?? WorldRules.Profile(catalogId)?.Building;

    public static string ItemName(string catalogId) => Item(catalogId)?.Name ?? catalogId;

    public static string Quantity(int count, string unit) => $"{count} {unit}{(count == 1 ? "" : "s")}";

    public static string Coin(Currency currency) => currency switch
    {
        Currency.Gold => "gold",
        Currency.Silver => "silver",
        _ => "copper"
    };

    public static string Wallet(Coins coins) => $"{coins.Copper} copper · {coins.Silver} silver · {coins.Gold} gold";

    /// <summary>What the wallet lacks for a price, such as "Need 3 more silver", or null when it is enough.</summary>
    public static string? Shortfall(Coins wallet, Coins price)
    {
        if (wallet.Covers(price))
            return null;
        var parts = new List<string>();
        if (price.Gold > wallet.Gold)
            parts.Add($"{price.Gold - wallet.Gold} more gold");
        if (price.Silver > wallet.Silver)
            parts.Add($"{price.Silver - wallet.Silver} more silver");
        if (price.Copper > wallet.Copper)
            parts.Add($"{price.Copper - wallet.Copper} more copper");
        return "Need " + string.Join(", ", parts) + (CoveredByExchange(wallet, price) ? " · exchange in Wallet" : "");
    }

    /// <summary>
    /// Whether one-way exchanges, gold to silver to copper, would let the wallet pay the price. Uses the
    /// wallet's real rates, so it agrees with what the Wallet tab can do.
    /// </summary>
    public static bool CoveredByExchange(Coins wallet, Coins price)
    {
        long gold = wallet.Gold - price.Gold;
        if (gold < 0)
            return false;
        long silver = wallet.Silver - price.Silver;
        long silverRate = Rules.CoinExchangeRate(Currency.Gold, Currency.Silver);
        if (silver < 0)
        {
            long trades = (-silver + silverRate - 1) / silverRate;
            if (trades > gold)
                return false;
            gold -= trades;
            silver += trades * silverRate;
        }
        long copper = wallet.Copper - price.Copper;
        if (copper >= 0)
            return true;
        long copperRate = Rules.CoinExchangeRate(Currency.Silver, Currency.Copper);
        long neededSilver = (-copper + copperRate - 1) / copperRate;
        return silver + gold * silverRate >= neededSilver;
    }

    public static string Price(Coins price)
    {
        var parts = new List<string>();
        if (price.Gold != 0)
            parts.Add($"{price.Gold} gold");
        if (price.Silver != 0)
            parts.Add($"{price.Silver} silver");
        if (price.Copper != 0)
            parts.Add($"{price.Copper} copper");
        return parts.Count == 0 ? "Free" : string.Join(" + ", parts);
    }

    public static string Delta(Coins delta)
    {
        var parts = new List<string>();
        void Add(long amount, string name)
        {
            if (amount != 0)
                parts.Add($"{(amount > 0 ? "+" : "−")}{Math.Abs(amount)} {name}");
        }
        Add(delta.Gold, "gold");
        Add(delta.Silver, "silver");
        Add(delta.Copper, "copper");
        return string.Join(", ", parts);
    }

    /// <summary>What is missing to pay <paramref name="price"/>, and whether exchanging coins down would cover it.</summary>
    public static string Missing(Coins wallet, Coins price)
    {
        var missing = new Coins(Math.Max(0, price.Copper - wallet.Copper), Math.Max(0, price.Silver - wallet.Silver),
            Math.Max(0, price.Gold - wallet.Gold));
        return CoveredByExchange(wallet, price)
            ? $"Need {Price(missing)}. You can exchange higher-value coins to cover it."
            : $"Need {Price(missing)}";
    }

    public static string Clock(long milliseconds)
    {
        var time = TimeSpan.FromMilliseconds(Math.Max(0, milliseconds));
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }

    public static string Duration(long milliseconds)
    {
        var time = TimeSpan.FromMilliseconds(Math.Max(0, milliseconds));
        if (time.TotalDays >= 1)
            return $"{(int)time.TotalDays} d {time.Hours} h";
        if (time.TotalHours >= 1)
            return $"{(int)time.TotalHours} h {time.Minutes} min";
        return time.Minutes == 0 && time.Ticks > 0 ? "under 1 min" : $"{time.Minutes} min";
    }

    public static string When(DateTimeOffset time) =>
        time.ToLocalTime().ToString("MMM d, HH:mm", CultureInfo.InvariantCulture);

    public static string Status(DistrictStatus status) => status switch
    {
        DistrictStatus.Locked => "Locked",
        DistrictStatus.Available => "Available",
        DistrictStatus.Planned => "Awaiting first home",
        DistrictStatus.Active => "Active",
        DistrictStatus.Dormant => "Dormant",
        DistrictStatus.Recovering => "Recovering",
        _ => status.ToString()
    };

    public static string ConditionName(Condition condition) => condition switch
    {
        Condition.Intact => "Intact",
        Condition.Damaged => "Damaged",
        Condition.Severe => "Heavily damaged",
        Condition.Critical => "Critical",
        Condition.Ruined => "Ruined",
        _ => condition.ToString()
    };

    public static string Incident(string ruleId) =>
        Rules.Incidents.FirstOrDefault(rule => rule.Id == ruleId)?.Name ?? ruleId;

    public static string Error(string code) => code switch
    {
        "ok" => "Done.",
        "invalid_focus_preset" => "Choose a 30-, 60-, or 180-minute session.",
        "invalid_focus_duration" => "Set a duration from 1 to 720 minutes.",
        "focus_guard_unavailable" => "This mode does not support tracking the active app.",
        "focus_not_stopwatch" => "Stop & collect is available only for stopwatch sessions.",
        "focus_already_running" => "A study session is already running.",
        "focus_not_found" => "Study session not found.",
        "invalid_study_break_settings" => "Check the study interval and break duration.",
        "study_break_unavailable" => "That break is no longer available.",
        "study_subject_name" => "Enter a subject name from 1 to 60 characters.",
        "study_subject_duplicate" => "A subject already has that name.",
        "study_subject_unavailable" => "Choose an existing subject.",
        "study_task_title" => "Enter a title from 1 to 120 characters.",
        "study_task_target" => "A time goal needs a due date and a positive number of minutes.",
        "study_task_unavailable" => "This study task is unavailable. Reopen it to start a timer.",
        "study_category_unavailable" => "Choose a subject or a task from that subject.",
        "study_session_time" => "Choose today or an earlier date and enter 1–1,440 minutes.",
        "study_session_unavailable" => "This session could not be found.",
        "study_note_length" => "Keep the note within 500 characters.",
        "study_weekly_target" => "Enter a weekly target from 1 to 10,080 minutes.",
        "invalid_conversion" => "Exchange gold for silver or silver for copper.",
        "invalid_amount" => "Enter a valid amount.",
        "insufficient_coins" => "Not enough coins.",
        "resident_capacity" => "There aren't enough resident slots. Build or repair a building to make room.",
        "resident_kind_unavailable" => "This resident type is unavailable in your current era.",
        "balance_limit" => "The balance limit has been reached.",
        "invalid_district" => "Invalid district.",
        "district_already_open" => "This district is already open.",
        "district_locked" => "Study longer or open the preceding district.",
        "item_not_for_sale" => "This item is unavailable for purchase.",
        "district_not_open" => "Open this district first.",
        "blueprint_already_owned" => "You own this blueprint. Rebuild it from the gold blueprints list.",
        "requires_intact_base" => "The original building must be intact.",
        "facility_slot_occupied" => "This facility slot is occupied.",
        "fuel_site_exists" => "The city already has a fuel site. Select it to see its upgrades.",
        "blueprint_not_found" => "Blueprint not found.",
        "blueprint_already_placed" => "This blueprint is already attached to a building.",
        "utilities_required" => "Restore electricity and water first.",
        "item_locked" => "Study longer or choose a district that can support this item.",
        "district_requires_recovery" => "The district is dormant. Repair its utilities and refill the reserve.",
        "residents_required" => "The district needs residents.",
        "item_limit" => "The building limit has been reached.",
        "capacity_exceeded" => "The district cannot support that load.",
        "lot_not_required" => "This item uses a facility slot.",
        "lot_out_of_range" => "This lot is unavailable.",
        "lot_occupied" => "This lot is occupied.",
        "building_not_found" => "Building not found.",
        "building_fixed" => "This building cannot be moved or demolished.",
        "same_lot" => "The building is already on this lot.",
        "capacity_in_use" => "Reduce demand to base capacity before removing this upgrade.",
        "food_required" => "Provide at least one hour of food first.",
        "food_storage_limit" => "Insufficient storage. Build another store or use food first.",
        "food_quote_changed" => "Era changed. Check the new market price.",
        "vehicle_locked" => "Unlock this vehicle's era first.",
        "vehicle_owned" => "Already in your garage.",
        "vehicle_display" => "Choose up to four different vehicles you own.",
        "driver_conflict" => "Driver assignment changed. Choose the driver again.",
        "driver_unavailable" => "Choose a current resident.",
        "vehicle_configuration" => "Check the vehicle, paint and driver.",
        "era_progress" => "Check the remaining goals in Eras.",
        "repair_not_needed" => "This building is intact.",
        "first_home_required" => "Build the first home to start utility service.",
        "repair_sources_first" => "Repair electricity and water first.",
        "reserve_limit" => "The reserve is near its 144-hour limit.",
        "district_not_dormant" => "The district is not dormant.",
        "no_held_reserve" => "No saved reserve remains. Refill the supply.",
        "district_protected" => "District 1 doesn't need emergency supplies.",
        "supply_limit" => "Each district holds up to three crates.",
        "operation_conflict" => "A conflicting operation was found. Try again.",
        _ => code
    };

    public static string Event(string type) => type switch
    {
        "focus_started" => "Study started",
        "land_bought" => "Land purchased",
        "residents_recruited" => "Residents recruited",
        "era_advanced" => "Era advanced",
        "world_upgraded" => "Switched to the unified map",
        "world_event_warned" => "Incident warning",
        "world_event_rescheduled" => "Incident rescheduled",
        "world_event_started" => "Incident started",
        "world_event_ended" => "Incident ended",
        "world_event_averted" => "Riot prevented",
        "world_outage" => "Service interruption",
        "world_services_restored" => "Services restored",
        "vehicle_repaired" => "Public vehicle repaired",
        "vehicle_bought" => "Vehicle purchased",
        "vehicle_display" => "Street vehicles updated",
        "vehicle_configured" => "Garage settings changed",
        "food_bought" => "Food purchased",
        "food_started" => "Food reserve opened",
        "food_shortage_loss" => "Food shortage",
        "focus_completed" => "Session completed",
        "study_streak_reward" => "Study streak bonus",
        "focus_cancelled" => "Session canceled",
        "focus_interrupted" => "Session interrupted",
        "coins_converted" => "Coins exchanged",
        "district_opened" => "District opened",
        "building_bought" => "Building purchased",
        "building_upgraded" => "Building upgraded",
        "blueprint_rebuilt" => "Rebuilt from blueprint",
        "building_moved" => "Building moved",
        "building_demolished" => "Building demolished",
        "building_repaired" => "Building repaired",
        "utility_pack" => "Utilities refilled",
        "district_recovering" => "District recovering",
        "supplies_bought" => "Supplies purchased",
        "auto_topup_changed" => "Auto-refill changed",
        "district_activated" => "District activated",
        "utilities_restored" => "Utilities restored",
        "utilities_lost" => "Utility outage",
        "district_dormant" => "District went dormant",
        "outage_decay" => "Outage damage",
        "incident_warned" => "Incident warning",
        "incident_finished" => "Incident outcome",
        _ => type
    };

    /// <summary>A short detail line for a history entry, from the fields it carries.</summary>
    public static string Detail(HistoryEntry entry)
    {
        JsonElement data = entry.Data;
        if (data.ValueKind != JsonValueKind.Object)
            return "";
        var parts = new List<string>();
        if (data.TryGetProperty("targetMinutes", out JsonElement minutes) && minutes.ValueKind == JsonValueKind.Number)
        {
            if (minutes.GetInt32() > 0)
                parts.Add($"{minutes.GetInt32()} min");
            else if (data.TryGetProperty("elapsedMilliseconds", out JsonElement elapsed) && elapsed.GetInt64() > 0)
                parts.Add($"Stopwatch · {Duration(elapsed.GetInt64())}");
            else
                parts.Add("Stopwatch");
        }
        if (data.TryGetProperty("ruleId", out JsonElement rule) && rule.ValueKind == JsonValueKind.String)
            parts.Add(Incident(rule.GetString()!));
        if (data.TryGetProperty("catalogId", out JsonElement catalog) && catalog.ValueKind == JsonValueKind.String)
            parts.Add(ItemName(catalog.GetString()!));
        if (data.TryGetProperty("districtId", out JsonElement district) && district.ValueKind == JsonValueKind.Number)
            parts.Add($"K{district.GetInt32()}");
        if (data.TryGetProperty("automatic", out JsonElement automatic) && automatic.ValueKind == JsonValueKind.True)
            parts.Add("Auto-refill");
        if (data.TryGetProperty("damagedIds", out JsonElement damaged) && damaged.ValueKind == JsonValueKind.Array)
            parts.Add($"{damaged.GetArrayLength()} targets damaged");
        return string.Join(" · ", parts);
    }
}
