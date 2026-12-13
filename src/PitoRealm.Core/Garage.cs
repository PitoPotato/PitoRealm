namespace PitoRealm.Core;

public enum DriverMode { Rotate, Parked, Preferred }
public sealed record VehicleModel(string Id, Era Era, string Name, int CopperCost);
public sealed record OwnedVehicle(string ModelId, int PaidCopper, DateTimeOffset PurchasedAtUtc,
    int PaletteId = 0, DriverMode Mode = DriverMode.Rotate, int? PreferredResidentId = null);
public sealed record DriverView(int Id, string KindId);
public sealed record GarageView(IReadOnlyList<OwnedVehicle> Vehicles, IReadOnlyList<string> DisplayOrder,
    IReadOnlyList<DriverView> Drivers)
{
    public static readonly GarageView Empty = new([], [], []);
}
public sealed record PurchaseVehicle(string ModelId) : GameCommand;
public sealed record SetVehicleDisplay(string[] ModelIds) : GameCommand;
public sealed record ConfigureVehicle(string ModelId, int PaletteId, DriverMode Mode, int? PreferredResidentId = null,
    string? TransferFrom = null) : GameCommand;

public static class GarageRules
{
    public static IReadOnlyList<VehicleModel> Models { get; } = Array.AsReadOnly<VehicleModel>([
        new("camp_board", Era.Primitive, "Wooden board", 1),
        new("stone_cart", Era.Stone, "Stone cart", 2),
        new("bronze_chariot", Era.Bronze, "Handcar", 2),
        new("medieval_carriage", Era.Medieval, "Horse carriage", 3),
        new("industrial_bicycle", Era.Industrial, "Bicycle", 4),
        new("modern_car", Era.Modern, "City car", 6),
        new("future_hover", Era.Future, "Maglev", 8)
    ]);

    internal static GarageView View(WorldData w) => new(w.Vehicles.ToArray(), w.DisplayOrder.ToArray(),
        w.Residents.Select(r => new DriverView(r.Id, r.KindId)).ToArray());

    internal static void Release(WorldData w, int? driver)
    {
        if (driver is null) return;
        int index = w.Vehicles.FindIndex(v => v.PreferredResidentId == driver);
        if (index >= 0)
            w.Vehicles[index] = w.Vehicles[index] with { Mode = DriverMode.Parked, PreferredResidentId = null };
    }

    internal static CommandResult Execute(ChangeSet changes, GameCommand command, DateTimeOffset at)
    {
        WorldData w = changes.State.World!;
        switch (command)
        {
            case PurchaseVehicle buy:
                var model = Models.FirstOrDefault(m => m.Id == buy.ModelId);
                if (model is null || model.Era > w.Era) return CommandResult.Error("vehicle_locked");
                if (w.Vehicles.Any(v => v.ModelId == model.Id)) return CommandResult.Error("vehicle_owned");
                if (changes.State.Wallet.Copper < model.CopperCost) return CommandResult.Error("insufficient_coins");
                var vehicle = new OwnedVehicle(model.Id, model.CopperCost, at);
                w.Vehicles.Add(vehicle);
                changes.Record("vehicle_bought", at, vehicle, new(-model.CopperCost));
                return CommandResult.Ok(model.Id);
            case SetVehicleDisplay display:
                if (display.ModelIds is not { Length: <= 4 } ids || ids.Distinct().Count() != ids.Length ||
                    ids.Any(id => w.Vehicles.All(v => v.ModelId != id))) return CommandResult.Error("vehicle_display");
                if (ids.SequenceEqual(w.DisplayOrder)) return CommandResult.Ok();
                w.DisplayOrder = [.. ids];
                changes.Record("vehicle_display", at, display);
                return CommandResult.Ok();
            case ConfigureVehicle config:
                int index = w.Vehicles.FindIndex(v => v.ModelId == config.ModelId);
                if (index < 0 || config.PaletteId is < 0 or > 2 || !Enum.IsDefined(config.Mode))
                    return CommandResult.Error("vehicle_configuration");
                int? driver = config.PreferredResidentId;
                if ((config.Mode == DriverMode.Preferred) != driver.HasValue ||
                    driver.HasValue && !w.Residents.Any(r => r.Id == driver)) return CommandResult.Error("driver_unavailable");
                OwnedVehicle? other = driver is null ? null :
                    w.Vehicles.Find(v => v.ModelId != config.ModelId && v.PreferredResidentId == driver);
                if (config.TransferFrom != other?.ModelId) return CommandResult.Error("driver_conflict");
                var updated = w.Vehicles[index] with { Mode = config.Mode, PaletteId = config.PaletteId, PreferredResidentId = driver };
                if (w.Vehicles[index] == updated) return CommandResult.Ok();
                if (other is not null) Release(w, driver);
                w.Vehicles[index] = updated;
                changes.Record("vehicle_configured", at, config);
                return CommandResult.Ok();
            default: return CommandResult.Error("world_command_unavailable");
        }
    }
}
