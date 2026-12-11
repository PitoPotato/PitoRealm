using System.Runtime.InteropServices;
using System.Text.Json;

namespace PitoRealm.Desktop.Wallpaper;

/// <summary>Where the strip sits. <see cref="Monitor"/> is a device name such as \\.\DISPLAY2; null means the primary monitor.</summary>
internal sealed record StripPlacement(string? Monitor = null, bool Hidden = false);

/// <summary>One monitor, in physical pixels.</summary>
internal sealed record Display(string Device, Native.RECT Bounds, Native.RECT Work, bool Primary, IntPtr Handle)
{
    public int Width => Bounds.Right - Bounds.Left;
    public int Height => Bounds.Bottom - Bounds.Top;
    public int Number { get; private init; }

    /// <summary>Monitors from left to right.</summary>
    public static IReadOnlyList<Display> List()
    {
        var displays = new List<Display>();
        Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (monitor, _, _, _) =>
        {
            var info = new Native.MONITORINFOEX { Size = Marshal.SizeOf<Native.MONITORINFOEX>() };
            if (Native.GetMonitorInfoEx(monitor, ref info))
            {
                displays.Add(new Display(info.Device, info.Monitor, info.Work,
                    (info.Flags & Native.MONITORINFOF_PRIMARY) != 0, monitor));
            }
            return true;
        }, IntPtr.Zero);
        return displays.OrderBy(display => display.Bounds.Left).ThenBy(display => display.Bounds.Top)
            .Select((display, index) => display with { Number = index + 1 }).ToList();
    }

    /// <summary>The chosen monitor, or the primary one when it is unplugged or none was chosen.</summary>
    public static Display? Find(string? device, IReadOnlyList<Display>? displays = null)
    {
        displays ??= List();
        return displays.FirstOrDefault(display => device is not null && display.Device == device)
               ?? displays.FirstOrDefault(display => display.Primary)
               ?? displays.FirstOrDefault();
    }
}

/// <summary>Keeps the strip placement in desktop.json beside the save file.</summary>
internal static class PlacementStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public static string PathFor(string databasePath) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(databasePath))!, "desktop.json");

    public static StripPlacement Load(string path)
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize<StripPlacement>(File.ReadAllText(path), Json) ?? new()
                : new();
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            // A broken preferences file only costs the user their placement, never the city.
            return new();
        }
    }

    public static void Save(string path, StripPlacement placement)
    {
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(placement, Json));
        File.Move(temporary, path, overwrite: true);
    }
}
