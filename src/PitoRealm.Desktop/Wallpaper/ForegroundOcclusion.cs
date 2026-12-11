using System.Runtime.InteropServices;
using System.Text;

namespace PitoRealm.Desktop.Wallpaper;

/// <summary>Tracks a single opaque foreground window covering the entire selected strip.</summary>
internal sealed class ForegroundOcclusion : IDisposable
{
    private const uint ForegroundEvent = 0x0003;
    private const uint LocationEvent = 0x800B;
    private const uint ExtendedFrameBounds = 9;
    private const uint Cloaked = 14;
    private const int NoCornerRoundingInset = 12;
    private readonly Action changed;
    private readonly WinEventHandler onEvent;
    private readonly IntPtr foregroundHook;
    private IntPtr locationHook;
    private IntPtr foreground;
    private Native.RECT? strip;
    private (IntPtr Parent, SceneLayout Layout)? placement;
    private bool covered;
    private bool eligible;

    public ForegroundOcclusion(Action changed)
    {
        this.changed = changed;
        onEvent = OnEvent;
        foregroundHook = SetWinEventHook(ForegroundEvent, ForegroundEvent, IntPtr.Zero, onEvent, 0, 0, 0);
    }

    public bool Track(IntPtr parent, SceneLayout layout, bool recheck)
    {
        if (placement == (parent, layout) && !recheck)
            return covered;
        placement = (parent, layout);
        var origin = new Native.POINT { X = layout.X, Y = layout.Y };
        Native.MapWindowPoints(parent, IntPtr.Zero, ref origin, 1);
        strip = new Native.RECT
        {
            Left = origin.X, Top = origin.Y, Right = origin.X + layout.Width, Bottom = origin.Y + layout.Height
        };
        return Refresh();
    }

    public void Clear()
    {
        if (locationHook != IntPtr.Zero)
        {
            UnhookWinEvent(locationHook);
            locationHook = IntPtr.Zero;
        }
        foreground = IntPtr.Zero;
        strip = null;
        placement = null;
        covered = false;
        eligible = false;
    }

    private void OnEvent(IntPtr hook, uint kind, IntPtr window, int objectId, int childId, uint thread, uint time)
    {
        if (strip is null || (kind == LocationEvent && (window != foreground || objectId != 0 || childId != 0)))
            return;
        bool before = covered;
        if (Refresh() != before)
            changed();
    }

    private bool Refresh()
    {
        IntPtr active = GetForegroundWindow();
        if (active != foreground)
        {
            if (locationHook != IntPtr.Zero)
                UnhookWinEvent(locationHook);
            foreground = active;
            eligible = active != IntPtr.Zero && !IsDesktopSurface(active);
            uint thread = eligible ? GetWindowThreadProcessId(active, out _) : 0;
            locationHook = thread == 0 ? IntPtr.Zero :
                SetWinEventHook(LocationEvent, LocationEvent, IntPtr.Zero, onEvent, 0, thread, 0);
        }

        return covered = eligible && strip is { } bounds && Covers(active, bounds);
    }

    private static bool IsDesktopSurface(IntPtr window)
    {
        var className = new StringBuilder(64);
        return GetClassName(window, className, className.Capacity) == 0 ||
            className.ToString() is "Progman" or "WorkerW" or "SHELLDLL_DefView" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";
    }

    private static bool Covers(IntPtr window, Native.RECT strip)
    {
        const int uncertain = Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_NOREDIRECTIONBITMAP;
        if (!Native.IsWindowVisible(window) || IsIconic(window) || (Native.GetWindowLong(window, Native.GWL_EXSTYLE) & uncertain) != 0 ||
            GetWindowRgnBox(window, out _) != 0 ||
            DwmGetWindowAttribute(window, Cloaked, out int cloaked, sizeof(int)) != 0 || cloaked != 0 ||
            DwmGetWindowAttribute(window, ExtendedFrameBounds, out Native.RECT bounds, Marshal.SizeOf<Native.RECT>()) != 0)
            return false;

        if (!Contains(bounds, strip))
            return false;

        bool square = IsZoomed(window);
        if (!square)
        {
            IntPtr monitor = MonitorFromRect(in strip, Native.MONITOR_DEFAULTTONEAREST);
            var info = new Native.MONITORINFOEX { Size = Marshal.SizeOf<Native.MONITORINFOEX>() };
            square = monitor != IntPtr.Zero && Native.GetMonitorInfoEx(monitor, ref info) && Contains(bounds, info.Monitor);
        }
        if (!square)
        {
            // Non-maximized windows may have rounded corners even when their DWM bounds cover the strip.
            bounds.Left += NoCornerRoundingInset;
            bounds.Top += NoCornerRoundingInset;
            bounds.Right -= NoCornerRoundingInset;
            bounds.Bottom -= NoCornerRoundingInset;
        }
        return Contains(bounds, strip);
    }

    private static bool Contains(Native.RECT outer, Native.RECT inner) =>
        outer.Left <= inner.Left && outer.Top <= inner.Top && outer.Right >= inner.Right && outer.Bottom >= inner.Bottom;

    public void Dispose()
    {
        Clear();
        if (foregroundHook != IntPtr.Zero)
            UnhookWinEvent(foregroundHook);
    }

    private delegate void WinEventHandler(IntPtr hook, uint kind, IntPtr window, int objectId, int childId, uint thread, uint time);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(uint minimum, uint maximum, IntPtr module, WinEventHandler handler,
        uint process, uint thread, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWinEvent(IntPtr hook);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder className, int capacity);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromRect(in Native.RECT rect, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int GetWindowRgnBox(IntPtr window, out Native.RECT bounds);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr window, uint attribute, out Native.RECT value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr window, uint attribute, out int value, int size);
}
