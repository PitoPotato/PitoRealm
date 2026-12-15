using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace PitoRealm.Desktop.Daily;

internal enum StudyHotkey
{
    Start = 1,
    Break = 2,
    SaveAndEnd = 3
}

/// <summary>
/// System-wide Ctrl+Alt+Shift shortcuts for the study timer, received by a hidden message-only window.
/// A shortcut that another app already owns is skipped and reported in <see cref="Unavailable"/>.
/// </summary>
internal sealed class StudyHotkeys : IDisposable
{
    public static readonly IReadOnlyList<(StudyHotkey Key, char Letter, string Action)> Bindings =
    [
        (StudyHotkey.Start, 'S', "Start a stopwatch session"),
        (StudyHotkey.Break, 'B', "Take a break or resume"),
        (StudyHotkey.SaveAndEnd, 'E', "Save & end the session")
    ];

    public const string Modifiers = "Ctrl+Alt+Shift";

    private const int HotkeyMessage = 0x0312;
    private const uint ModAlt = 0x1, ModControl = 0x2, ModShift = 0x4, ModNoRepeat = 0x4000;
    private static readonly IntPtr MessageOnlyParent = new(-3);

    private readonly HwndSource window;
    private readonly Action<StudyHotkey> pressed;
    private readonly List<StudyHotkey> registered = [];

    public StudyHotkeys(Action<StudyHotkey> pressed)
    {
        this.pressed = pressed;
        window = new HwndSource(new HwndSourceParameters("PitoRealm hotkeys") { ParentWindow = MessageOnlyParent, WindowStyle = 0 });
        window.AddHook(OnMessage);
        var unavailable = new List<string>();
        foreach ((StudyHotkey key, char letter, _) in Bindings)
        {
            if (RegisterHotKey(window.Handle, (int)key, ModControl | ModAlt | ModShift | ModNoRepeat, letter))
                registered.Add(key);
            else
                unavailable.Add(Label(letter));
        }
        Unavailable = unavailable;
    }

    /// <summary>Shortcuts that could not be registered, such as "Ctrl+Alt+Shift+S".</summary>
    public IReadOnlyList<string> Unavailable { get; }

    public static string Label(char letter) => $"{Modifiers}+{letter}";

    private IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == HotkeyMessage && Enum.IsDefined(typeof(StudyHotkey), wParam.ToInt32()))
        {
            handled = true;
            pressed((StudyHotkey)wParam.ToInt32());
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        foreach (StudyHotkey key in registered)
            UnregisterHotKey(window.Handle, (int)key);
        registered.Clear();
        window.RemoveHook(OnMessage);
        window.Dispose();
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);
}
