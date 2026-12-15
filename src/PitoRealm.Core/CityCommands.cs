namespace PitoRealm.Core;

internal static class CityCommands
{
    public static CommandResult Execute(ChangeSet changes, GameCommand command, DateTimeOffset at, long awakeTicks,
        Func<bool>? focusActivity) =>
        command switch
        {
            StartFocus start when Rules.RewardFor(start.Minutes) is not null => CreateFocus(changes, start.Minutes, at, awakeTicks),
            StartFocus => CommandResult.Error("invalid_focus_preset"),
            StartStudySession study => StartStudy(changes, study, at, awakeTicks, focusActivity),
            SwitchStudySubject change => SwitchSubject(changes, change, at, awakeTicks),
            ConfigureStudyBreaks configure => ConfigureBreaks(changes, configure),
            BeginStudyBreak begin => BeginBreak(changes, begin, awakeTicks),
            EndStudyBreak end => EndBreak(changes, end, awakeTicks, focusActivity),
            StopFocus stop => Save(changes, stop.SessionId, at, awakeTicks, stopwatchOnly: true),
            SaveFocus save => Save(changes, save.SessionId, at, awakeTicks),
            CancelFocus cancel => Cancel(changes, cancel, at, awakeTicks),
            ConvertCoins convert => Convert(changes, convert, at),
            OpenDistrict open => Open(changes, open, at),
            PurchaseBuilding purchase => Purchase(changes, purchase, at),
            PlaceBlueprint place => Place(changes, place, at),
            MoveBuilding move => Move(changes, move, at),
            DemolishBuilding demolish => Demolish(changes, demolish, at),
            RepairBuilding repair => Repair(changes, repair, at),
            BuyUtilityPack pack => BuyPack(changes, pack, at),
            ResumeDistrict resume => Resume(changes, resume, at),
            BuySupplies supplies => Stock(changes, supplies, at),
            SetAutoTopUp settings => UpdateSettings(changes, settings, at),
            _ => CommandResult.Error("unknown_command")
        };

    private static CommandResult StartStudy(ChangeSet changes, StartStudySession command, DateTimeOffset at,
        long awakeTicks, Func<bool>? focusActivity)
    {
        if (command.TargetMinutes is < Rules.MinimumFocusMinutes or > Rules.MaximumFocusMinutes)
            return CommandResult.Error("invalid_focus_duration");
        if (command.GuardEnabled && focusActivity is null)
            return CommandResult.Error("focus_guard_unavailable");
        StudyBreakSettings? breaks = command.Breaks ?? changes.State.BreakSettings;
        if (breaks is { IsValid: false })
            return CommandResult.Error("invalid_study_break_settings");
        if (ResolveSubject(changes.State.Study, command.StudySubjectId, command.StudyTaskId) is { } invalid)
            return invalid;
        string? subjectId = command.StudyTaskId is { } taskId
            ? changes.State.Study!.Tasks.Find(item => item.Id == taskId)!.SubjectId : command.StudySubjectId;

        return CreateFocus(changes, command.TargetMinutes.GetValueOrDefault(), at, awakeTicks,
            command.GuardEnabled ? focusActivity : null, subjectId, command.StudyTaskId, breaks, command.PauseWhenAway);
    }

    /// <summary>Returns an error when the subject or task cannot be studied, otherwise null.</summary>
    private static CommandResult? ResolveSubject(StudyProfile? profile, string? subjectId, string? taskId)
    {
        if (taskId is not null)
        {
            StudyTask? task = profile?.Tasks.Find(item => item.Id == taskId && item.CompletedOn is null);
            if (task is null)
                return CommandResult.Error("study_task_unavailable");
            if (subjectId is not null && subjectId != task.SubjectId)
                return CommandResult.Error("study_category_unavailable");
            return null;
        }
        return subjectId is not null && profile?.Subjects.Exists(subject => subject.Id == subjectId) != true
            ? CommandResult.Error("study_subject_unavailable") : null;
    }

    private static CommandResult SwitchSubject(ChangeSet changes, SwitchStudySubject command, DateTimeOffset at, long awakeTicks)
    {
        if (changes.State.Focus is not { Status: FocusStatus.Running } session || session.Id != command.SessionId)
            return CommandResult.Error("focus_not_found");
        if (ResolveSubject(changes.State.Study, command.StudySubjectId, command.StudyTaskId) is { } invalid)
            return invalid;
        string? subjectId = command.StudyTaskId is { } taskId
            ? changes.State.Study!.Tasks.Find(item => item.Id == taskId)!.SubjectId : command.StudySubjectId;
        if (subjectId == session.StudySubjectId && command.StudyTaskId == session.StudyTaskId)
            return CommandResult.Ok(session.Id);

        long elapsed = session.ElapsedAt(awakeTicks);
        long current = elapsed - session.Parts.Sum(part => part.ElapsedTicks);
        // Under a minute on the old subject is a correction of the choice, not study worth its own entry.
        if (current >= Rules.MinimumSavedStudyTicks)
            session.Parts.Add(new FocusPart
            {
                StudySubjectId = session.StudySubjectId,
                StudyTaskId = session.StudyTaskId,
                ElapsedTicks = current
            });
        session.StudySubjectId = subjectId;
        session.StudyTaskId = command.StudyTaskId;
        changes.Record("focus_subject_switched", at, new { session = session.Id, subject = subjectId, task = command.StudyTaskId });
        changes.Dirty = true;
        return CommandResult.Ok(session.Id);
    }

    private static CommandResult CreateFocus(ChangeSet changes, int minutes, DateTimeOffset at, long awakeTicks,
        Func<bool>? focusActivity = null, string? studySubjectId = null, string? studyTaskId = null,
        StudyBreakSettings? breaks = null, bool pauseWhenAway = false)
    {
        if (changes.State.Focus is not null)
            return CommandResult.Error("focus_already_running");

        // Break time belongs to one session: each session starts with an empty bank and a fresh interval.
        changes.State.StudyBreakBankTicks = 0;
        changes.State.StudyBreakProgress = null;
        var session = new FocusData
        {
            Id = Guid.NewGuid().ToString("N"),
            StudySubjectId = studySubjectId,
            StudyTaskId = studyTaskId,
            Minutes = minutes,
            Reward = minutes >= 180 ? Currency.Gold : minutes >= 60 ? Currency.Silver : Currency.Copper,
            StartedAt = at,
            StartedAwakeTicks = awakeTicks,
            GuardEnabled = focusActivity is not null,
            PauseWhenAway = pauseWhenAway,
            ActiveSinceAwakeTicks = awakeTicks,
            GuardPausedAt = focusActivity?.Invoke() == true ? awakeTicks : null,
            Breaks = breaks is null ? null : new FocusBreakData
            {
                Settings = breaks,
                NextStudyTicks = breaks.StudyMinutes * TimeSpan.TicksPerMinute
            }
        };
        changes.State.Focus = session;
        changes.Record("focus_started", at, session.ToView(awakeTicks));
        return CommandResult.Ok(session.Id);
    }

    private static CommandResult ConfigureBreaks(ChangeSet changes, ConfigureStudyBreaks command)
    {
        if (command.Settings is not { IsValid: true })
            return CommandResult.Error("invalid_study_break_settings");
        changes.State.BreakSettings = command.Settings;
        changes.Dirty = true;
        return CommandResult.Ok();
    }

    private static CommandResult BeginBreak(ChangeSet changes, BeginStudyBreak command, long awake)
    {
        if (changes.State.Focus is not { } session || session.Id != command.SessionId)
            return CommandResult.Error("focus_not_found");
        if (session.Breaks is not { Settings.Mode: StudyBreakMode.Accumulate, PauseStartedAt: null } breaks ||
            changes.State.StudyBreakBankTicks <= 0)
            return CommandResult.Error("study_break_unavailable");

        session.ElapsedTicks = session.ElapsedAt(awake);
        breaks.Begin(session, awake, changes.State.StudyBreakBankTicks);
        changes.Dirty = true;
        return CommandResult.Ok(session.Id);
    }

    private static CommandResult EndBreak(ChangeSet changes, EndStudyBreak command, long awake, Func<bool>? focusActivity)
    {
        if (changes.State.Focus is not { } session || session.Id != command.SessionId)
            return CommandResult.Error("focus_not_found");
        if (session.Breaks is not { PauseStartedAt: not null } breaks)
            return CommandResult.Error("study_break_unavailable");

        breaks.Resume(changes, awake);
        session.MarkActive(awake);
        if (session.GuardEnabled)
            session.ObserveGuard(focusActivity?.Invoke() == true, awake);
        changes.Dirty = true;
        return CommandResult.Ok(session.Id);
    }

    private static CommandResult Cancel(ChangeSet changes, CancelFocus command, DateTimeOffset at, long awakeTicks)
    {
        GameState state = changes.State;
        if (state.Focus is not { } session || session.Id != command.SessionId)
            return state.LastFocus is { Status: FocusStatus.Completed } completed && completed.Id == command.SessionId
                ? CommandResult.Ok(completed.Id) : CommandResult.Error("focus_not_found");

        session.Breaks?.ChargeBank(changes, awakeTicks);
        FinishFocus(changes, session, FocusStatus.Cancelled, at, session.ElapsedAt(awakeTicks));
        return CommandResult.Ok(session.Id);
    }

    private static CommandResult Save(ChangeSet changes, string sessionId, DateTimeOffset at, long awakeTicks,
        bool stopwatchOnly = false)
    {
        GameState state = changes.State;
        if (state.Focus is not { } session || session.Id != sessionId)
            return state.LastFocus is { } finished && finished.Id == sessionId &&
                (finished.Status == FocusStatus.Completed || IsTooShort(finished)) &&
                (!stopwatchOnly || finished.IsStopwatch)
                ? CommandResult.Ok(finished.Id) : CommandResult.Error("focus_not_found");
        if (stopwatchOnly && !session.IsStopwatch)
            return CommandResult.Error("focus_not_stopwatch");
        session.Breaks?.ChargeBank(changes, awakeTicks);
        long elapsed = session.ElapsedAt(awakeTicks);
        // Less than a minute of study is not a session: it leaves no history entry and no reward.
        FinishFocus(changes, session, elapsed < Rules.MinimumSavedStudyTicks ? FocusStatus.Cancelled : FocusStatus.Completed,
            at, elapsed, awakeTicks);
        return CommandResult.Ok(session.Id);
    }

    private static bool IsTooShort(FocusData session) =>
        session.Status == FocusStatus.Cancelled && session.ElapsedTicks < Rules.MinimumSavedStudyTicks;

    public static void FinishFocus(ChangeSet changes, FocusData session, FocusStatus status,
        DateTimeOffset at, long elapsedTicks, long awakeTicks = 0)
    {
        GameState state = changes.State;
        long unusedBreakTicks = state.StudyBreakBankTicks;
        // Unused break time ends with the session that earned it.
        state.StudyBreakBankTicks = 0;
        state.StudyBreakProgress = null;
        session.ElapsedTicks = elapsedTicks;
        session.Status = status;
        session.EndedAt = at;
        state.Focus = null;
        state.LastFocus = session;
        if (status == FocusStatus.Completed)
        {
            long minutes = elapsedTicks / TimeSpan.TicksPerMinute;
            Coins reward = Rules.FocusEarnings(minutes);
            session.TimerSummary = new(session.IsStopwatch ? null : session.Minutes,
                (session.Breaks?.BreakTicksAt(awakeTicks) ?? 0) / TimeSpan.TicksPerMillisecond,
                unusedBreakTicks / TimeSpan.TicksPerMillisecond, reward);
            session.Reward = reward.Gold > 0 ? Currency.Gold : reward.Silver > 0 ? Currency.Silver : Currency.Copper;
            state.CompletedMinutes = checked(state.CompletedMinutes + minutes);
            changes.Record("focus_completed", at, session.ToView(0), reward);
            StudyTracking.RecordFocus(changes, session, at);
            Simulation.AutoTopUp(changes, at);
        }
        else
        {
            changes.Record(status == FocusStatus.Cancelled ? "focus_cancelled" : "focus_interrupted",
                at, session.ToView(0));
        }
    }

    private static CommandResult Convert(ChangeSet changes, ConvertCoins command, DateTimeOffset at)
    {
        int rate = Rules.CoinExchangeRate(command.From, command.To);
        if (rate == 0)
            return CommandResult.Error("invalid_conversion");
        if (command.Amount <= 0 || command.Amount > long.MaxValue / rate)
            return CommandResult.Error("invalid_amount");

        Coins price = Coins.Of(command.From, command.Amount);
        Coins proceeds = Coins.Of(command.To, command.Amount * rate);
        if (!changes.State.Wallet.Covers(price))
            return CommandResult.Error("insufficient_coins");
        if (changes.State.Wallet.Copper > long.MaxValue - proceeds.Copper ||
            changes.State.Wallet.Silver > long.MaxValue - proceeds.Silver)
            return CommandResult.Error("balance_limit");

        changes.Record("coins_converted", at, new { command.From, command.To, command.Amount, rate }, proceeds - price);
        return CommandResult.Ok();
    }

    private static CommandResult Open(ChangeSet changes, OpenDistrict command, DateTimeOffset at)
    {
        GameState state = changes.State;
        if (command.DistrictId < 2 || command.DistrictId > Rules.Districts.Count)
            return CommandResult.Error("invalid_district");
        if (state.District(command.DistrictId) is not null)
            return CommandResult.Error("district_already_open");

        DistrictRule rule = Rules.Districts[command.DistrictId - 1];
        if (state.CompletedMinutes < rule.RequiredMinutes || state.District(command.DistrictId - 1) is null)
            return CommandResult.Error("district_locked");
        if (!state.Wallet.Covers(rule.OpeningPrice))
            return CommandResult.Error("insufficient_coins");

        state.Districts.Add(DistrictData.Open(command.DistrictId));
        changes.Record("district_opened", at, new { districtId = command.DistrictId }, default(Coins) - rule.OpeningPrice);
        return CommandResult.Ok();
    }

    private static CommandResult Purchase(ChangeSet changes, PurchaseBuilding command, DateTimeOffset at)
    {
        GameState state = changes.State;
        if (string.IsNullOrEmpty(command.CatalogId) || !Rules.Items.TryGetValue(command.CatalogId, out CatalogItem? item)
            || !item.Purchasable)
            return CommandResult.Error("item_not_for_sale");
        if (state.District(command.DistrictId) is not { } district)
            return CommandResult.Error("district_not_open");
        if (item.Price.Gold > 0 && item.Limit == LimitScope.City &&
            state.Blueprints.Any(blueprint => blueprint.CatalogId == item.Id))
            return CommandResult.Error("blueprint_already_owned");

        BuildingData? existing = district.Facility(item.Kind);
        BuildingData? upgrading = item.Upgrades is not null ? existing : null;
        if (item.Upgrades is not null &&
            (upgrading is null || upgrading.CatalogId != item.Upgrades || upgrading.Condition != Condition.Intact))
            return CommandResult.Error("requires_intact_base");
        if (item.Lots == 0 && item.Upgrades is null && existing is not null)
            return CommandResult.Error("facility_slot_occupied");

        string? error = CheckPlacement(state, district, item, command.Lot, upgrading?.Id);
        if (error is not null)
            return CommandResult.Error(error);
        if (!state.Wallet.Covers(item.Price))
            return CommandResult.Error("insufficient_coins");

        if (upgrading is not null)
        {
            upgrading.CatalogId = item.Id;
            changes.Record("building_upgraded", at, new { buildingId = upgrading.Id, catalogId = item.Id, districtId = district.Id },
                default(Coins) - item.Price);
            return CommandResult.Ok(upgrading.Id);
        }

        BlueprintData? blueprint = null;
        if (item.Price.Gold > 0)
        {
            blueprint = new() { Id = Guid.NewGuid().ToString("N"), CatalogId = item.Id };
            state.Blueprints.Add(blueprint);
        }
        return AddBuilding(changes, item, district, command.Lot, blueprint, item.Price, at, "building_bought");
    }

    private static CommandResult Place(ChangeSet changes, PlaceBlueprint command, DateTimeOffset at)
    {
        GameState state = changes.State;
        BlueprintData? blueprint = state.Blueprints.Find(item => item.Id == command.EntitlementId);
        if (blueprint is null)
            return CommandResult.Error("blueprint_not_found");
        if (blueprint.PlacedBuildingId is not null)
            return CommandResult.Error("blueprint_already_placed");
        if (state.District(command.DistrictId) is not { } district)
            return CommandResult.Error("district_not_open");

        CatalogItem item = Rules.Items[blueprint.CatalogId];
        string? error = CheckPlacement(state, district, item, command.Lot);
        if (error is not null)
            return CommandResult.Error(error);
        if (!district.HasServices(at))
            return CommandResult.Error("utilities_required");
        Coins price = Rules.RepairPrice(item, Condition.Ruined);
        if (!state.Wallet.Covers(price))
            return CommandResult.Error("insufficient_coins");
        return AddBuilding(changes, item, district, command.Lot, blueprint, price, at, "blueprint_rebuilt");
    }

    private static CommandResult AddBuilding(ChangeSet changes, CatalogItem item, DistrictData district,
        int? lot, BlueprintData? blueprint, Coins price, DateTimeOffset at, string activity)
    {
        long number = changes.State.NextBuilding++;
        var building = new BuildingData
        {
            Id = FormattableString.Invariant($"b{number:D12}"),
            Order = number,
            CatalogId = item.Id,
            Lot = lot,
            EntitlementId = blueprint?.Id
        };
        district.Buildings.Add(building);
        if (blueprint is not null)
            blueprint.PlacedBuildingId = building.Id;
        changes.Record(activity, at, new
        {
            buildingId = building.Id, catalogId = item.Id, districtId = district.Id, lot, entitlementId = blueprint?.Id
        }, default(Coins) - price);
        Simulation.ReconcileDistrict(changes, district, at);
        return CommandResult.Ok(building.Id);
    }

    private static string? CheckPlacement(GameState state, DistrictData district, CatalogItem item, int? lot,
        string? ignoredBuilding = null)
    {
        if (item.RequiredMinutes > state.CompletedMinutes || item.MinimumDistrict > district.Id)
            return "item_locked";
        if (item.Kind == BuildingKind.Housing && district.Status == DistrictStatus.Dormant && ignoredBuilding is null)
            return "district_requires_recovery";
        if (item.RequiresResidents && !district.HasResidents)
            return "residents_required";
        if (item.Limit == LimitScope.District && district.Buildings.Any(building =>
                building.Id != ignoredBuilding && building.CatalogId == item.Id) ||
            item.Limit == LimitScope.City && state.Districts.Any(zone =>
                zone.Buildings.Any(building => building.CatalogId == item.Id && building.Id != ignoredBuilding)))
            return "item_limit";

        int reserved = district.Buildings.Where(building => building.Id != ignoredBuilding).Sum(building => building.Item.Load);
        if (reserved + item.Load > district.PurchasedCapacity)
            return "capacity_exceeded";

        if (item.Lots == 0)
            return lot is null ? null : "lot_not_required";
        if (lot is not { } first || first < 0 || first > Rules.LotsAt(district.Id, state.CompletedMinutes) - item.Lots)
            return "lot_out_of_range";
        return district.Buildings.Any(building => building.Id != ignoredBuilding && building.Lot is { } start &&
            start < first + item.Lots && first < start + building.Item.Lots) ? "lot_occupied" : null;
    }

    private static CommandResult Move(ChangeSet changes, MoveBuilding command, DateTimeOffset at)
    {
        GameState state = changes.State;
        if (state.Locate(command.BuildingId) is not { } location)
            return CommandResult.Error("building_not_found");
        (DistrictData district, BuildingData building) = location;
        if (building.Lot is null)
            return CommandResult.Error("building_fixed");
        if (building.Lot == command.Lot)
            return CommandResult.Error("same_lot");

        string? error = CheckPlacement(state, district, building.Item, command.Lot, building.Id);
        if (error is not null)
            return CommandResult.Error(error);
        if (state.Wallet.Copper < 1)
            return CommandResult.Error("insufficient_coins");

        building.Lot = command.Lot;
        changes.Record("building_moved", at, new { buildingId = building.Id, districtId = district.Id, command.Lot }, new(-1));
        return CommandResult.Ok(building.Id);
    }

    private static CommandResult Demolish(ChangeSet changes, DemolishBuilding command, DateTimeOffset at)
    {
        GameState state = changes.State;
        if (state.Locate(command.BuildingId) is not { } location)
            return CommandResult.Error("building_not_found");
        (DistrictData district, BuildingData building) = location;
        if (!building.Item.Purchasable)
            return CommandResult.Error("building_fixed");
        if (building.Item.Kind == BuildingKind.Capacity && district.ReservedLoad > Rules.BaseCapacity)
            return CommandResult.Error("capacity_in_use");

        district.Buildings.Remove(building);
        if (building.EntitlementId is { } entitlement)
            state.Blueprints.First(blueprint => blueprint.Id == entitlement).PlacedBuildingId = null;
        changes.Record("building_demolished", at, new { buildingId = building.Id, districtId = district.Id });
        Simulation.ReconcileDistrict(changes, district, at);
        return CommandResult.Ok(building.Id);
    }

    private static CommandResult Repair(ChangeSet changes, RepairBuilding command, DateTimeOffset at)
    {
        if (changes.State.Locate(command.BuildingId) is not { } location)
            return CommandResult.Error("building_not_found");
        (DistrictData district, BuildingData building) = location;
        if (building.Condition == Condition.Intact)
            return CommandResult.Error("repair_not_needed");
        if (building.Lot is not null && !district.HasServices(at))
            return CommandResult.Error("utilities_required");

        Coins price = Rules.RepairPrice(building.Item, building.Condition);
        if (!changes.State.Wallet.Covers(price))
            return CommandResult.Error("insufficient_coins");

        Condition previous = building.Condition;
        building.Condition = Condition.Intact;
        changes.Record("building_repaired", at, new { buildingId = building.Id, districtId = district.Id, previous },
            default(Coins) - price);
        Simulation.ReconcileDistrict(changes, district, at);
        return CommandResult.Ok(building.Id);
    }

    private static CommandResult BuyPack(ChangeSet changes, BuyUtilityPack command, DateTimeOffset at)
    {
        if (changes.State.District(command.DistrictId) is not { } district)
            return CommandResult.Error("district_not_open");
        if (district.Status == DistrictStatus.Planned)
            return CommandResult.Error("first_home_required");
        if (district.Status == DistrictStatus.Dormant && !district.HasSources)
            return CommandResult.Error("repair_sources_first");
        if (district.ReserveAt(at) > Rules.MaximumReserve.Ticks - Rules.Pack.Ticks)
            return CommandResult.Error("reserve_limit");
        if (changes.State.Wallet.Copper < 1)
            return CommandResult.Error("insufficient_coins");

        Simulation.AddPack(changes, district, at, automatic: false);
        return CommandResult.Ok();
    }

    private static CommandResult Resume(ChangeSet changes, ResumeDistrict command, DateTimeOffset at)
    {
        if (changes.State.District(command.DistrictId) is not { } district)
            return CommandResult.Error("district_not_open");
        if (district.Status != DistrictStatus.Dormant)
            return CommandResult.Error("district_not_dormant");
        if (!district.HasSources)
            return CommandResult.Error("repair_sources_first");
        if (district.HeldReserveTicks == 0)
            return CommandResult.Error("no_held_reserve");

        Simulation.StartRecovery(district, at, district.HeldReserveTicks);
        changes.Record("district_recovering", at, new { districtId = district.Id, district.ReserveUntil });
        return CommandResult.Ok();
    }

    private static CommandResult Stock(ChangeSet changes, BuySupplies command, DateTimeOffset at)
    {
        if (changes.State.District(command.DistrictId) is not { } district)
            return CommandResult.Error("district_not_open");
        if (district.Id < 2)
            return CommandResult.Error("district_protected");
        if (command.Quantity <= 0 || command.Quantity > Rules.SupplyCapacity)
            return CommandResult.Error("invalid_amount");
        if (district.Supplies + command.Quantity > Rules.SupplyCapacity)
            return CommandResult.Error("supply_limit");
        if (changes.State.Wallet.Copper < command.Quantity)
            return CommandResult.Error("insufficient_coins");

        district.Supplies += command.Quantity;
        changes.Record("supplies_bought", at, new { districtId = district.Id, command.Quantity }, new(-command.Quantity));
        return CommandResult.Ok();
    }

    private static CommandResult UpdateSettings(ChangeSet changes, SetAutoTopUp command, DateTimeOffset at)
    {
        if (changes.State.AutoTopUp != command.Enabled)
        {
            changes.State.AutoTopUp = command.Enabled;
            changes.Record("auto_topup_changed", at, new { command.Enabled });
        }
        return CommandResult.Ok();
    }
}
