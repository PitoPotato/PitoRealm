using Microsoft.Win32;

namespace PitoRealm.Desktop.Daily;

internal enum StartupState
{
    Off,
    On,
    /// <summary>Windows starts a PitoRealm.Desktop.exe from another folder, usually an older copy.</summary>
    OtherCopy
}

/// <summary>
/// The "Start with Windows" switch: a value under the current user's Run key that opens PitoRealm in the background.
/// No administrator rights are needed and the value goes away when the switch is turned off.
/// </summary>
internal sealed class StartupRegistration(string keyPath = StartupRegistration.RunKey, string valueName = "PitoRealm")
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string Argument = "--background";

    /// <summary>The executable to register, or null when PitoRealm runs through <c>dotnet</c> (development builds).</summary>
    public static string? CurrentExecutable => Environment.ProcessPath is { } path &&
        !string.Equals(Path.GetFileNameWithoutExtension(path), "dotnet", StringComparison.OrdinalIgnoreCase) ? path : null;

    public static string CommandFor(string executable) => $"\"{Path.GetFullPath(executable)}\" {Argument}";

    /// <summary>The executable a Run command starts: the quoted part, or everything before the first space.</summary>
    public static string? ExecutableOf(string? command)
    {
        string text = command?.Trim() ?? "";
        if (text.Length == 0)
            return null;
        if (text[0] == '"')
        {
            int end = text.IndexOf('"', 1);
            return end > 1 ? text[1..end] : null;
        }
        int space = text.IndexOf(' ');
        return space < 0 ? text : text[..space];
    }

    public string? ReadCommand()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath);
        return key?.GetValue(valueName) as string;
    }

    public StartupState Read(string executable)
    {
        string? registered = ExecutableOf(ReadCommand());
        if (registered is null)
            return StartupState.Off;
        try
        {
            return string.Equals(Path.GetFullPath(registered), Path.GetFullPath(executable), StringComparison.OrdinalIgnoreCase)
                ? StartupState.On : StartupState.OtherCopy;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return StartupState.OtherCopy;
        }
    }

    public void Enable(string executable)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath, writable: true);
        key.SetValue(valueName, CommandFor(executable), RegistryValueKind.String);
    }

    public void Disable()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }
}
