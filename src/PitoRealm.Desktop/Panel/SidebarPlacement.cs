using System.Windows;
using System.Windows.Interop;
using PitoRealm.Desktop.Scene;
using PitoRealm.Desktop.Wallpaper;

namespace PitoRealm.Desktop.Panel;

internal static class SidebarPlacement
{
    internal static void Apply(Window window, StripPlacement placement)
    {
        if (Display.Find(placement.Monitor) is not { } display)
            return;

        double scale = Native.GetDpiForMonitor(display.Handle, Native.MDT_EFFECTIVE_DPI, out uint dpi, out _) == 0
            ? dpi / 96.0 : 1.0;
        Native.RECT work = display.Work;
        int Pixels(double dip) => (int)Math.Round(dip * scale);
        int inset = Pixels(12);
        int stripSpace = placement.Hidden ? 0 : CityPainter.StripHeightDip;
        int bottomSpace = Pixels(stripSpace + 64);
        int width = Math.Max(1, Math.Min(Pixels(window.Width), work.Right - work.Left - 2 * inset));
        int height = Math.Max(1, Math.Min(Pixels(window.Height), work.Bottom - work.Top - bottomSpace - inset));
        IntPtr handle = new WindowInteropHelper(window).EnsureHandle();
        Native.SetWindowPos(handle, IntPtr.Zero, work.Right - inset - width, work.Bottom - bottomSpace - height,
            width, height, Native.SWP_NOACTIVATE | Native.SWP_NOZORDER);
    }
}
