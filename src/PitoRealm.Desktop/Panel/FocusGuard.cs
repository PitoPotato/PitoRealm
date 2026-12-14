using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace PitoRealm.Desktop.Panel;

internal sealed record FocusGuardSettings(bool Enabled, bool IncludeBrowsers, string[] Apps,
    int AwayMinutes = FocusGuardSettings.DefaultAwayMinutes)
{
    /// <summary>Minutes without keyboard or mouse input before a session pauses. 0 turns it off.</summary>
    public const int DefaultAwayMinutes = 5;

    public static FocusGuardSettings Default { get; } = new(false, false,
    ["cs2", "dota2", "FortniteClient-Win64-Shipping", "League of Legends", "Minecraft.Windows", "RobloxPlayerBeta",
        "VALORANT-Win64-Shipping"]);

    public static string[] ParseApps(string text) => text.Split(['\r', '\n', ',', ';'], StringSplitOptions.RemoveEmptyEntries)
        .Select(CleanName).Where(name => name.Length is > 0 and <= 128)
        .Distinct(StringComparer.OrdinalIgnoreCase).Take(64).ToArray();

    private static string CleanName(string value)
    {
        string name = value.Trim();
        return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4].TrimEnd() : name;
    }
}

/// <summary>Samples the foreground process on demand. Session activity never leaves the process.</summary>
internal sealed class FocusGuard
{
    private static readonly string[] Browsers =
        ["chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "Arc", "zen", "CocCoc", "browser"];

    private readonly string settingsPath;
    private HashSet<string> blocked = new(StringComparer.OrdinalIgnoreCase);
    private int lastProcessId;
    private string? lastProcessName;

    public FocusGuard(string databasePath)
    {
        settingsPath = Path.ChangeExtension(Path.GetFullPath(databasePath), ".study.json");
        Settings = LoadSettings();
        Apply(Settings);
    }

    public FocusGuardSettings Settings { get; private set; }

    public void Apply(FocusGuardSettings settings)
    {
        Settings = settings;
        IEnumerable<string> names = settings.IncludeBrowsers ? settings.Apps.Concat(Browsers) : settings.Apps;
        Volatile.Write(ref blocked, new HashSet<string>(names, StringComparer.OrdinalIgnoreCase));
    }

    public void Save(FocusGuardSettings settings)
    {
        string temporary = settingsPath + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(settings));
            File.Move(temporary, settingsPath, overwrite: true);
        }
        catch (IOException)
        {
            // The in-memory setting still applies to this session.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private FocusGuardSettings LoadSettings()
    {
        try
        {
            if (File.Exists(settingsPath) && JsonSerializer.Deserialize<FocusGuardSettings>(File.ReadAllText(settingsPath)) is
                { Apps: not null } settings)
                return settings with { Apps = FocusGuardSettings.ParseApps(string.Join('\n', settings.Apps)) };
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (JsonException)
        {
        }
        return FocusGuardSettings.Default;
    }

    public bool IsBlocked()
    {
        int processId = ForegroundProcessId();
        if (processId != lastProcessId)
        {
            lastProcessId = processId;
            lastProcessName = ReadProcessName(processId);
        }
        return lastProcessName is not null && Volatile.Read(ref blocked).Contains(lastProcessName);
    }

    /// <summary>How long there has been no keyboard or mouse input, once that reaches the away limit; otherwise null.</summary>
    public TimeSpan? AwayFor()
    {
        int minutes = Settings.AwayMinutes;
        if (minutes <= 0)
            return null;
        var input = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref input))
            return null;
        // Both counters wrap every 49.7 days; unsigned subtraction keeps the difference right.
        TimeSpan idle = TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - input.Time));
        return idle >= TimeSpan.FromMinutes(minutes) ? idle : null;
    }

    public static string? ReadForegroundApp() => ReadProcessName(ForegroundProcessId());

    private static int ForegroundProcessId()
    {
        IntPtr window = GetForegroundWindow();
        return window != IntPtr.Zero && GetWindowThreadProcessId(window, out int processId) != 0 ? processId : 0;
    }

    private static string? ReadProcessName(int processId)
    {
        if (processId <= 0 || processId == Environment.ProcessId)
            return null;
        try
        {
            using Process process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo info);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);
}
