using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Desktop.Panel;

namespace PitoRealm.Desktop.Wallpaper;

/// <summary>The launcher is painted beside the strip. Explorer owns desktop mouse input, so a
/// second, almost transparent, button-sized child receives clicks on the desktop input layer.</summary>
internal sealed class SceneLauncher(string appName, Action toggle, Action redraw) : IDisposable
{
    private const string ClassName = "PitoRealm.DesktopButton";
    private const int HeightDip = 40;
    private const int HandCursor = 32649;
    private const int GutterDip = 8;
    private const int RightInsetDip = 12;
    private static readonly Native.WindowProcedure Procedure = WindowProc;
    private static readonly Typeface Typeface = new(PanelFonts.Lexend, FontStyles.Normal,
        FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Brush Surface = Frozen(0x1E, 0x2C, 0x38);
    private static readonly Brush HoverSurface = Frozen(0x33, 0x46, 0x53);
    private static readonly Brush Border = Frozen(0x55, 0x6B, 0x76);
    private static readonly Brush Accent = Frozen(0xFE, 0xD5, 0x8D);
    private static readonly Brush Ink = Frozen(0xF3, 0xE9, 0xDA);

    [ThreadStatic]
    private static SceneLauncher? owner;

    private IntPtr visual;
    private IntPtr input;
    private IntPtr visualParent;
    private IntPtr inputParent;
    private IntPtr memoryDc;
    private IntPtr bitmap;
    private IntPtr bits;
    private BitmapSource? icon;
    private (IntPtr Strip, IntPtr Icons, int X, int Y, int Width, int Height)? lastBounds;
    private (string Caption, bool Paused, bool Hovered, int Width, int Height, double Dpi)? lastPaint;
    private int width;
    private int height;
    private double lastDpi;
    private int preferredWidth;
    private bool hovered;
    private bool pressed;

    public void Show(DesktopHost host, IntPtr strip, IntPtr plotPicker, SceneLayout layout, bool stripHidden,
        string caption, bool paused, IntPtr instance)
    {
        IntPtr desktopInput = Native.GetParent(host.Icons);
        if (visualParent != host.Parent || inputParent != desktopInput || !Native.IsWindow(visual) || !Native.IsWindow(input))
        {
            Dispose();
            if (desktopInput == IntPtr.Zero || !Create(host.Parent, desktopInput, instance))
                return;
        }

        double dpi = layout.DpiScale;
        int Unit(double dip) => (int)Math.Round(dip * dpi);
        if (lastDpi != dpi)
        {
            lastDpi = dpi;
            preferredWidth = Unit(Measure(appName, dpi).Width + 56);
        }
        int launcherWidth = Math.Min(layout.Width - 2 * Unit(RightInsetDip), preferredWidth);
        int launcherHeight = Unit(HeightDip);
        int x = layout.X + layout.Width - Unit(RightInsetDip) - launcherWidth;
        int y = layout.Y + (stripHidden ? layout.Height : 0) - launcherHeight - Unit(GutterDip);
        if (launcherWidth <= 0 || launcherHeight <= 0)
            return;
        IntPtr inputBelow = plotPicker == IntPtr.Zero ? host.Icons : plotPicker;
        var bounds = (strip, inputBelow, x, y, launcherWidth, launcherHeight);
        bool moved = lastBounds != bounds || Native.GetWindow(visual, Native.GW_HWNDNEXT) != strip ||
            Native.GetWindow(input, Native.GW_HWNDNEXT) != inputBelow ||
            !Native.IsWindowVisible(visual) || !Native.IsWindowVisible(input);
        if (moved)
        {
            var hitOrigin = new Native.POINT { X = x, Y = y };
            Native.MapWindowPoints(host.Parent, inputParent, ref hitOrigin, 1);
            if (!Position(visual, strip, x, y, launcherWidth, launcherHeight) ||
                !Position(input, inputBelow, hitOrigin.X, hitOrigin.Y, launcherWidth, launcherHeight))
            {
                Dispose();
                return;
            }
            lastBounds = bounds;
        }

        var paint = (caption, paused, hovered, launcherWidth, launcherHeight, dpi);
        if (moved || lastPaint != paint)
        {
            if (!PaintButton(caption, paused, launcherWidth, launcherHeight, dpi))
            {
                Dispose();
                return;
            }
            lastPaint = paint;
            Native.InvalidateRect(visual, IntPtr.Zero, false);
            Native.UpdateWindow(visual);
        }
    }

    private bool Create(IntPtr desktopVisual, IntPtr desktopInput, IntPtr instance)
    {
        var windowClass = new Native.WNDCLASSEX
        {
            Size = (uint)Marshal.SizeOf<Native.WNDCLASSEX>(),
            WindowProc = Marshal.GetFunctionPointerForDelegate(Procedure),
            Instance = instance,
            Cursor = Native.LoadCursor(IntPtr.Zero, new IntPtr(HandCursor)),
            ClassName = ClassName
        };
        if (Native.RegisterClassEx(ref windowClass) == 0 && Marshal.GetLastWin32Error() != Native.ERROR_CLASS_ALREADY_EXISTS)
            return false;

        owner = this;
        visual = Native.CreateWindowEx(Native.WS_EX_LAYERED | Native.WS_EX_NOACTIVATE | Native.WS_EX_TRANSPARENT,
            ClassName, appName, Native.WS_CHILD | Native.WS_DISABLED, 0, 0, 1, 1, desktopVisual,
            IntPtr.Zero, instance, IntPtr.Zero);
        if (visual != IntPtr.Zero)
        {
            input = Native.CreateWindowEx(Native.WS_EX_LAYERED | Native.WS_EX_NOACTIVATE, ClassName,
                $"Open city panel {appName}", Native.WS_CHILD, 0, 0, 1, 1, desktopInput,
                IntPtr.Zero, instance, IntPtr.Zero);
        }
        if (input == IntPtr.Zero || !Native.SetLayeredWindowAttributes(visual, 0, 255, Native.LWA_ALPHA) ||
            !Native.SetLayeredWindowAttributes(input, 0, 1, Native.LWA_ALPHA))
        {
            Dispose();
            return false;
        }

        visualParent = desktopVisual;
        inputParent = desktopInput;
        return true;
    }

    private static bool Position(IntPtr window, IntPtr below, int x, int y, int width, int height)
    {
        IntPtr previous = Native.GetWindow(below, Native.GW_HWNDPREV);
        uint flags = Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW;
        if (previous == window)
            flags |= Native.SWP_NOZORDER;
        return Native.SetWindowPos(window, previous, x, y, width, height, flags) &&
               Native.GetWindow(window, Native.GW_HWNDNEXT) == below;
    }

    private bool PaintButton(string caption, bool paused, int w, int h, double dpi)
    {
        if (w != width || h != height || bitmap == IntPtr.Zero)
        {
            ReleaseBitmap();
            memoryDc = Native.CreateCompatibleDC(IntPtr.Zero);
            var header = new Native.BITMAPINFOHEADER
            {
                Size = (uint)Marshal.SizeOf<Native.BITMAPINFOHEADER>(),
                Width = w, Height = -h, Planes = 1, BitCount = 32
            };
            bitmap = Native.CreateDIBSection(memoryDc, ref header, Native.DIB_RGB_COLORS, out bits, IntPtr.Zero, 0);
            if (memoryDc == IntPtr.Zero || bitmap == IntPtr.Zero)
                return false;
            Native.SelectObject(memoryDc, bitmap);
            width = w;
            height = h;
        }

        icon ??= TrayIcon.WindowIcon();
        double dipWidth = w / dpi, dipHeight = h / dpi;
        var drawing = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(drawing, BitmapScalingMode.NearestNeighbor);
        using (DrawingContext context = drawing.RenderOpen())
        {
            context.DrawRectangle(hovered ? HoverSurface : Surface, null, new Rect(0, 0, dipWidth, dipHeight));
            context.DrawRectangle(null, new Pen(hovered || paused ? Accent : Border, 1 / dpi),
                new Rect(0.5 / dpi, 0.5 / dpi, dipWidth - 1 / dpi, dipHeight - 1 / dpi));
            FormattedText text = Measure(caption, dpi, paused ? Accent : Ink);
            double left = Math.Max(8, (dipWidth - 30 - text.Width) / 2);
            context.DrawImage(icon, new Rect(left, (dipHeight - 22) / 2, 22, 22));
            context.DrawText(text, new Point(left + 30, (dipHeight - text.Height) / 2));
        }

        var frame = new RenderTargetBitmap(w, h, 96 * dpi, 96 * dpi, PixelFormats.Pbgra32);
        frame.Render(drawing);
        frame.CopyPixels(new Int32Rect(0, 0, w, h), bits, w * h * 4, w * 4);
        return true;
    }

    private static FormattedText Measure(string text, double dpi, Brush? brush = null) =>
        new(text, CultureInfo.GetCultureInfo("vi-VN"), FlowDirection.LeftToRight, Typeface, 13, brush ?? Ink, dpi);

    private static SolidColorBrush Frozen(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();
        return brush;
    }

    private static IntPtr WindowProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (owner is not { } button)
            return Native.DefWindowProc(hwnd, message, wParam, lParam);
        switch (message)
        {
            case Native.WM_MOUSEACTIVATE:
                return Native.MA_NOACTIVATE;
            case Native.WM_NCHITTEST when hwnd == button.visual:
                return Native.HTTRANSPARENT;
            case Native.WM_LBUTTONDOWN when hwnd == button.input:
                button.pressed = true;
                return IntPtr.Zero;
            case Native.WM_LBUTTONUP when hwnd == button.input:
                if (button.pressed)
                {
                    button.pressed = false;
                    button.OnClick();
                }
                return IntPtr.Zero;
            case Native.WM_MOUSEMOVE when hwnd == button.input:
                if (!button.hovered)
                {
                    var track = new Native.TRACKMOUSEEVENT
                    {
                        Size = (uint)Marshal.SizeOf<Native.TRACKMOUSEEVENT>(), Flags = Native.TME_LEAVE, Hwnd = hwnd
                    };
                    Native.TrackMouseEvent(ref track);
                    button.hovered = true;
                    button.RequestRedraw();
                }
                return IntPtr.Zero;
            case Native.WM_MOUSELEAVE when hwnd == button.input:
                button.hovered = button.pressed = false;
                button.RequestRedraw();
                return IntPtr.Zero;
            case Native.WM_CANCELMODE when hwnd == button.input:
                button.pressed = false;
                return IntPtr.Zero;
            case Native.WM_PAINT:
                IntPtr dc = Native.BeginPaint(hwnd, out Native.PAINTSTRUCT paint);
                try
                {
                    if (hwnd == button.visual && button.bitmap != IntPtr.Zero)
                        Native.BitBlt(dc, 0, 0, button.width, button.height, button.memoryDc, 0, 0, Native.SRCCOPY);
                    else
                        Native.FillRect(dc, ref paint.Paint, Native.GetStockObject(Native.BLACK_BRUSH));
                }
                finally
                {
                    Native.EndPaint(hwnd, ref paint);
                }
                return IntPtr.Zero;
            case Native.WM_ERASEBKGND:
                return 1;
            default:
                return Native.DefWindowProc(hwnd, message, wParam, lParam);
        }
    }

    private void OnClick() => toggle();
    private void RequestRedraw() => redraw();

    public void Hide()
    {
        if (Native.IsWindowVisible(input))
            Native.ShowWindow(input, Native.SW_HIDE);
        if (Native.IsWindowVisible(visual))
            Native.ShowWindow(visual, Native.SW_HIDE);
        pressed = hovered = false;
    }

    private void ReleaseBitmap()
    {
        if (memoryDc != IntPtr.Zero)
            Native.DeleteDC(memoryDc);
        if (bitmap != IntPtr.Zero)
            Native.DeleteObject(bitmap);
        memoryDc = bitmap = bits = IntPtr.Zero;
        width = height = 0;
    }

    public void Dispose()
    {
        if (Native.IsWindow(input))
            Native.DestroyWindow(input);
        if (Native.IsWindow(visual))
            Native.DestroyWindow(visual);
        visual = input = visualParent = inputParent = IntPtr.Zero;
        lastBounds = null;
        lastPaint = null;
        pressed = hovered = false;
        ReleaseBitmap();
        if (owner == this)
            owner = null;
    }
}
