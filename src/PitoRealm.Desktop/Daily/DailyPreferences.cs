using System.Text.Json;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Daily;

/// <summary>Everyday conveniences, kept in daily.json beside the save.</summary>
/// <param name="Hotkeys">Ctrl+Alt+Shift shortcuts that start, pause and save a study session from any app.</param>
/// <param name="DailyBackups">Copy the save once a day and keep the last <see cref="SaveBackups.Keep"/> copies.</param>
internal sealed record DailyPreferences(bool Hotkeys = true, bool DailyBackups = true)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>
    /// An isolated home (automated tests) starts without global hotkeys, so a test run never takes the shortcuts
    /// from the player's own city. They can still be turned on in Settings.
    /// </summary>
    public static DailyPreferences Default => new(Hotkeys: !EngineOptions.HasCustomHome);

    public static string PathFor(string databasePath) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(databasePath))!, "daily.json");

    public static DailyPreferences Load(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<DailyPreferences>(File.ReadAllText(path), Json) ?? Default : Default;
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            return Default;
        }
    }

    public static void Save(string path, DailyPreferences preferences)
    {
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(preferences, Json));
        File.Move(temporary, path, overwrite: true);
    }
}
