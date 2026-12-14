using System.Runtime.InteropServices;
using System.Text;

namespace PitoRealm.Desktop.Wallpaper;

/// <summary>
/// Tells whether opaque top-level windows together hide the strip, so its animation can pause.
/// </summary>
/// <remarks>
/// Windows are taken in z-order and their rectangles are cut out of the strip one after another,
/// so two snapped windows or a stack of windows count as cover just like one maximized window.
/// Window events only schedule a check; bursts such as a window drag become a single check.
/// </remarks>
internal sealed class StripOcclusion : IDisposable
{
    private const uint ForegroundEvent = 0x0003;
    private const uint MoveSizeEndEvent = 0x000B;
    private const uint MinimizeStartEvent = 0x0016;
    private const uint MinimizeEndEvent = 0x0017;
    private const uint DestroyEvent = 0x8001;
    private const uint HideEvent = 0x8003;
    private const uint LocationEvent = 0x800B;
    private const uint CloakedEvent = 0x8017;
    private const uint UncloakedEvent = 0x8018;
    private const uint OutOfContext = 0;
    private const uint ExtendedFrameBounds = 9;
    private const uint Cloaked = 14;
    private const uint RootAncestor = 2;
    private const uint CheckDelay = 80;
    private const int WindowCaption = 0x00C00000;
    private const int WindowThickFrame = 0x00040000;

    /// <summary>Share of the strip that may stay visible while it still counts as hidden.</summary>
    /// <remarks>Absorbs rounded window corners and hairline seams between snapped windows.</remarks>
    public const double HiddenTolerance = 0.005;

    private readonly Action changed;
    private readonly WinEventHandler onEvent;
    private readonly TimerProcedure onTimer;
    private readonly Native.EnumWindowsProc onWindow;
    private readonly List<IntPtr> hooks = [];
    private readonly List<Native.RECT> covers = [];
    private readonly StringBuilder className = new(64);
    private IntPtr locationHook;
    private IntPtr foreground;
    private IntPtr checkTimer;
    private Native.RECT? strip;
    private (IntPtr Parent, SceneLayout Layout)? placement;
    private bool covered;

    public StripOcclusion(Action changed)
    {
        this.changed = changed;
        onEvent = OnEvent;
        onTimer = OnTimer;
        onWindow = OnWindow;
        Hook(ForegroundEvent, ForegroundEvent);
        Hook(MoveSizeEndEvent, MoveSizeEndEvent);
        Hook(MinimizeStartEvent, MinimizeEndEvent);
        Hook(DestroyEvent, HideEvent);
        Hook(CloakedEvent, UncloakedEvent);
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
        StopCheck();
        if (locationHook != IntPtr.Zero)
        {
            UnhookWinEvent(locationHook);
            locationHook = IntPtr.Zero;
        }
        foreground = IntPtr.Zero;
        strip = null;
        placement = null;
        covered = false;
    }

    /// <summary>Area of the target left uncovered after cutting out each cover, in square pixels.</summary>
    public static long VisibleArea(Native.RECT target, IEnumerable<Native.RECT> covers)
    {
        var visible = new List<Native.RECT> { target };
        var next = new List<Native.RECT>();
        foreach (Native.RECT cover in covers)
        {
            next.Clear();
            foreach (Native.RECT piece in visible)
                Subtract(piece, cover, next);
            (visible, next) = (next, visible);
            if (visible.Count == 0)
                return 0;
        }
        long area = 0;
        foreach (Native.RECT piece in visible)
            area += (long)(piece.Right - piece.Left) * (piece.Bottom - piece.Top);
        return area;
    }

    /// <summary>True when the covers leave at most <see cref="HiddenTolerance"/> of the target visible.</summary>
    public static bool Hides(Native.RECT target, IEnumerable<Native.RECT> covers)
    {
        long total = (long)(target.Right - target.Left) * (target.Bottom - target.Top);
        return total > 0 && VisibleArea(target, covers) <= total * HiddenTolerance;
    }

    private static void Subtract(Native.RECT piece, Native.RECT cover, List<Native.RECT> output)
    {
        int left = Math.Max(piece.Left, cover.Left), right = Math.Min(piece.Right, cover.Right);
        int top = Math.Max(piece.Top, cover.Top), bottom = Math.Min(piece.Bottom, cover.Bottom);
        if (left >= right || top >= bottom)
        {
            output.Add(piece);
            return;
        }
        if (piece.Top < top)
            output.Add(piece with { Bottom = top });
        if (bottom < piece.Bottom)
            output.Add(piece with { Top = bottom });
        if (piece.Left < left)
            output.Add(new Native.RECT { Left = piece.Left, Top = top, Right = left, Bottom = bottom });
        if (right < piece.Right)
            output.Add(new Native.RECT { Left = right, Top = top, Right = piece.Right, Bottom = bottom });
    }

    private void Hook(uint first, uint last)
    {
        IntPtr hook = SetWinEventHook(first, last, IntPtr.Zero, onEvent, 0, 0, OutOfContext);
        if (hook != IntPtr.Zero)
            hooks.Add(hook);
    }

    private void OnEvent(IntPtr hook, uint kind, IntPtr window, int objectId, int childId, uint thread, uint time)
    {
        if (strip is null || objectId != 0 || childId != 0)
            return;
        if (kind == LocationEvent ? window != foreground :
            kind != ForegroundEvent && (window == IntPtr.Zero || GetAncestor(window, RootAncestor) != window))
            return;
        // Moves and drags arrive in bursts. Check once, shortly after the first event.
        if (checkTimer == IntPtr.Zero)
            checkTimer = Native.SetTimer(IntPtr.Zero, IntPtr.Zero, CheckDelay, Marshal.GetFunctionPointerForDelegate(onTimer));
    }

    private void OnTimer(IntPtr hwnd, uint message, IntPtr id, uint time)
    {
        StopCheck();
        if (strip is null)
            return;
        bool before = covered;
        if (Refresh() != before)
            changed();
    }

    private void StopCheck()
    {
        if (checkTimer == IntPtr.Zero)
            return;
        Native.KillTimer(IntPtr.Zero, checkTimer);
        checkTimer = IntPtr.Zero;
    }

    private bool Refresh()
    {
        IntPtr active = GetForegroundWindow();
        if (active != foreground)
        {
            if (locationHook != IntPtr.Zero)
                UnhookWinEvent(locationHook);
            foreground = active;
            // Maximize, snap and keyboard moves of the active window report only location changes.
            uint thread = active == IntPtr.Zero || IsDesktopSurface(active) ? 0 : GetWindowThreadProcessId(active, out _);
            locationHook = thread == 0 ? IntPtr.Zero :
                SetWinEventHook(LocationEvent, LocationEvent, IntPtr.Zero, onEvent, 0, thread, OutOfContext);
        }

        covers.Clear();
        covered = false;
        if (strip is { } bounds)
        {
            Native.EnumWindows(onWindow, IntPtr.Zero);
            covered = Hides(bounds, covers);
            covers.Clear();
        }
        return covered;
    }

    private bool OnWindow(IntPtr window, IntPtr parameter)
    {
        if (strip is not { } target)
            return false;
        if (IsDesktopSurface(window))
        {
            // EnumWindows walks down the z-order, and Progman is the desktop at the bottom.
            return className.ToString() != "Progman";
        }
        if (OpaqueBounds(window) is { } bounds &&
            bounds.Left < target.Right && bounds.Right > target.Left && bounds.Top < target.Bottom && bounds.Bottom > target.Top)
            covers.Add(bounds);
        return true;
    }

    private bool IsDesktopSurface(IntPtr window)
    {
        className.Clear();
        return GetClassName(window, className, className.Capacity) == 0 ||
            className.ToString() is "Progman" or "WorkerW" or "SHELLDLL_DefView" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";
    }

    private static Native.RECT? OpaqueBounds(IntPtr window)
    {
        if (!Native.IsWindowVisible(window) || IsIconic(window) || !LooksOpaque(window) ||
            GetWindowRgnBox(window, out _) != 0 ||
            DwmGetWindowAttribute(window, Cloaked, out int cloaked, sizeof(int)) != 0 || cloaked != 0 ||
            DwmGetWindowAttribute(window, ExtendedFrameBounds, out Native.RECT bounds, Marshal.SizeOf<Native.RECT>()) != 0 ||
            bounds.Right <= bounds.Left || bounds.Bottom <= bounds.Top)
            return null;
        return bounds;
    }

    /// <summary>Opaque windows hide what is under them. Overlays and see-through windows do not.</summary>
    /// <remarks>
    /// Chromium, Electron and UWP windows draw through DirectComposition (no redirection bitmap), so their
    /// pixels cannot be inspected. A framed window of that kind is an ordinary app window and counts as opaque;
    /// frameless ones, such as game and recording overlays, do not.
    /// </remarks>
    public static bool LooksOpaque(int style, int extendedStyle, (byte Alpha, uint Flags)? layered)
    {
        const int frame = WindowCaption | WindowThickFrame;
        if ((extendedStyle & Native.WS_EX_TRANSPARENT) != 0)
            return false;
        if ((extendedStyle & Native.WS_EX_LAYERED) != 0 &&
            (layered is not { Alpha: 255 } || (layered.Value.Flags & Native.LWA_COLORKEY) != 0))
            return false;
        return (extendedStyle & Native.WS_EX_NOREDIRECTIONBITMAP) == 0 || (style & frame) != 0;
    }

    private static bool LooksOpaque(IntPtr window)
    {
        int extended = Native.GetWindowLong(window, Native.GWL_EXSTYLE);
        (byte, uint)? layered = (extended & Native.WS_EX_LAYERED) != 0 &&
            GetLayeredWindowAttributes(window, out _, out byte alpha, out uint flags) ? (alpha, flags) : null;
        return LooksOpaque(Native.GetWindowLong(window, Native.GWL_STYLE), extended, layered);
    }

    public void Dispose()
    {
        Clear();
        foreach (IntPtr hook in hooks)
            UnhookWinEvent(hook);
        hooks.Clear();
    }

    private delegate void WinEventHandler(IntPtr hook, uint kind, IntPtr window, int objectId, int childId, uint thread, uint time);

    private delegate void TimerProcedure(IntPtr hwnd, uint message, IntPtr id, uint time);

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
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLayeredWindowAttributes(IntPtr window, out uint colorKey, out byte alpha, out uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint flags);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int GetWindowRgnBox(IntPtr window, out Native.RECT bounds);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr window, uint attribute, out Native.RECT value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr window, uint attribute, out int value, int size);
}
