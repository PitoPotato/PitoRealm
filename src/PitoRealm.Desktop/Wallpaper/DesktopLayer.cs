namespace PitoRealm.Desktop.Wallpaper;

/// <summary>The Explorer parent and, on a raised desktop, its separate wallpaper child.</summary>
internal readonly record struct DesktopHost(IntPtr Parent, IntPtr Wallpaper, IntPtr Icons)
{
    public bool IsBehindDesktopLayers(IntPtr strip) =>
        Native.GetParent(strip) == Parent && Native.GetWindow(strip, Native.GW_HWNDNEXT) == Wallpaper;

    public IntPtr InsertionPoint() => Wallpaper == IntPtr.Zero
        ? Native.HwndBottom
        : Native.GetWindow(Wallpaper, Native.GW_HWNDPREV);
}

internal static class DesktopLayer
{
    // Explorer uses this message to ensure the legacy wallpaper WorkerW exists.
    private const uint SpawnWorker = 0x052C;

    public static DesktopHost? Find()
    {
        IntPtr progman = Native.FindWindow("Progman", null);
        if (progman == IntPtr.Zero)
            return null;

        if (Locate(progman) is { } existing)
            return existing;

        Spawn(progman, 0xD, 1);
        if (Locate(progman) is { } raised)
            return raised;

        Spawn(progman, 0, 0);
        return Locate(progman);
    }

    public static DesktopHost? Locate()
    {
        IntPtr progman = Native.FindWindow("Progman", null);
        return progman == IntPtr.Zero ? null : Locate(progman);
    }

    private static DesktopHost? Locate(IntPtr progman)
    {
        IntPtr icons = Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (icons != IntPtr.Zero)
        {
            // On the raised desktop, insert immediately before the wallpaper itself, underneath
            // every existing sibling above it, including the icons and any desktop widgets.
            IntPtr wallpaper = Native.FindWindowEx(progman, icons, "WorkerW", null);
            if (wallpaper != IntPtr.Zero)
                return new(progman, wallpaper, icons);
            // A raised Progman without its wallpaper child can accept our HWND and paint messages
            // while displaying none of its pixels. Let Find request the wallpaper child first.
            if ((Native.GetWindowLong(progman, Native.GWL_EXSTYLE) & Native.WS_EX_NOREDIRECTIONBITMAP) != 0 ||
                Native.FindWindowEx(progman, IntPtr.Zero, "WorkerW", null) != IntPtr.Zero)
                return null;
            return new(progman, IntPtr.Zero, icons);
        }

        // On the classic desktop the wallpaper WorkerW sits behind a separate icon-host window.
        IntPtr iconHost = IntPtr.Zero;
        Native.EnumWindows((window, _) =>
        {
            icons = Native.FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (icons == IntPtr.Zero)
                return true;
            iconHost = window;
            return false;
        }, IntPtr.Zero);
        if (iconHost == IntPtr.Zero)
            return null;

        IntPtr worker = Native.FindWindowEx(IntPtr.Zero, iconHost, "WorkerW", null);
        return worker == IntPtr.Zero ? null : new(worker, IntPtr.Zero, icons);
    }

    private static void Spawn(IntPtr progman, nint wParam, nint lParam) =>
        Native.SendMessageTimeout(progman, SpawnWorker, wParam, lParam, Native.SMTO_NORMAL, 1000, out _);
}
