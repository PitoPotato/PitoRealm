using System.Text.Json;
using System.Text.Json.Serialization;
using PitoRealm.Core;

namespace PitoRealm.Host;

/// <summary>One JSON request per line in, one JSON response per line out.</summary>
public static class JsonBridge
{
    public static JsonSerializerOptions Json { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            AllowOutOfOrderMetadataProperties = true
        };
        json.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        return json;
    }

    public static object GetRules() => new
    {
        Rules.Version, Rules.Catalog, Rules.Districts, Rules.Incidents, Rules.BaseCapacity, Rules.MaximumLots,
        utilityPackHours = Rules.Pack.TotalHours, utilityReserveCapHours = Rules.MaximumReserve.TotalHours,
        lowReserveHours = Rules.LowReserve.TotalHours, noticeHours = Rules.WarnLead.TotalHours,
        damageHours = Rules.DamageAfter.TotalHours, ruinHours = Rules.RuinAfter.TotalHours,
        presets = new[] { 30, 60, 180 }.Select(minutes => new { minutes, currency = Rules.RewardFor(minutes) }),
        study = new { countdownMinimumMinutes = Rules.MinimumFocusMinutes, countdownMaximumMinutes = Rules.MaximumFocusMinutes,
            stopwatch = true, rewardsUseWholeBlocks = true, foregroundGuard = false },
        conversion = new[] { new { from = Currency.Gold, to = Currency.Silver, rate = Rules.CoinExchangeRate(Currency.Gold, Currency.Silver) },
                            new { from = Currency.Silver, to = Currency.Copper, rate = Rules.CoinExchangeRate(Currency.Silver, Currency.Copper) } },
        utilityPack = new { price = new Coins(1), hours = Rules.Pack.TotalHours },
        defenseSupply = new { price = new Coins(1), cap = Rules.SupplyCapacity, points = Rules.SupplyBonus },
        unified = new { WorldRules.Version, WorldRules.Eras, WorldRules.Catalog, WorldRules.Events, WorldRules.ResidentKinds,
            vehicleModels = GarageRules.Models, food = FoodRules.Eras, advancement = CityGoals.Targets,
            WorldRules.OutageWarning, WorldRules.OutageToRiot, WorldRules.MaximumSupplies,
            utilityPack = new { price = WorldRules.UtilityPackPrice },
            fuel = new { price = WorldRules.UtilityPackPrice, eras = WorldRules.Eras
                .Where(era => era.Era < Era.Industrial).Select(era => new { era.Era, fuel = WorldRules.FuelFor(era.Era) }) },
            powerGrid = new { price = WorldRules.UtilityPackPrice, WorldRules.EnergyPackUnits, WorldRules.EnergyStorageUnits,
                WorldRules.LocalBaseLoadPerHour, WorldRules.LocalAdditionalLoadPercent },
            kits = WorldRules.Eras.Select(era => new { era.Era, kit = WorldRules.Kit(era.Era) }) }
    };

    /// <summary>Strips a UTF-8 byte order mark that some clients write before the first line.</summary>
    public static string Normalize(string line) => line.TrimStart('﻿');

    public static string Handle(PitoRealmEngine engine, string line)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(line);
        string? id = null;
        try
        {
            using JsonDocument document = JsonDocument.Parse(Normalize(line));
            // Read the id before the full request so a malformed command still answers to its id.
            id = ReadId(document.RootElement);
            BridgeRequest request = document.RootElement.Deserialize<BridgeRequest>(Json)
                ?? throw new JsonException("A request object is required.");
            object result = request.Method switch
            {
                "snapshot" => engine.GetSnapshot(request.Interaction),
                "catalog" => GetRules(),
                "history" => engine.GetHistory(request.BeforeSequence, request.Limit ?? 50),
                "command" when request.Command is not null && !string.IsNullOrWhiteSpace(request.OperationId)
                    => engine.Execute(request.Command, request.OperationId),
                _ => throw new ArgumentException("Provide a method and, for commands, a command object and operationId.")
            };
            return JsonSerializer.Serialize(new { id, ok = true, result }, Json);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or NotSupportedException)
        {
            return JsonSerializer.Serialize(new
            {
                id, ok = false, error = new { code = "invalid_request", message = exception.Message }
            }, Json);
        }
    }

    private static string? ReadId(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            return null;
        foreach (JsonProperty property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, "id", StringComparison.OrdinalIgnoreCase))
                return property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : null;
        }
        return null;
    }

    private sealed record BridgeRequest(string? Id, string? Method, string? OperationId, GameCommand? Command,
        bool Interaction = false, long? BeforeSequence = null, int? Limit = null);
}
