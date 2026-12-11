using System.Runtime.InteropServices;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;

namespace PitoRealm.Desktop.Wallpaper;

/// <summary>The plot hit area on Explorer's desktop input layer.</summary>
internal sealed class ScenePlotPicker(Action<int> select, Action<StreetControl> activate, Action redraw) : IDisposable
{
    internal const string ClassName = "PitoRealm.PlotPicker";
    private const int HandCursor = 32649;
    private static readonly Native.WindowProcedure Procedure = WindowProc;

    [ThreadStatic]
    private static ScenePlotPicker? owner;

    private readonly Action<int> selectPlot = select;
    private IntPtr window;
    private IntPtr parent;
    private WorldView? world;
    private SceneLayout layout;
    private (IntPtr Icons, int X, int Y, int Width, int Height)? bounds;
    private (int Width, Coins Wallet)? hudLayout;
    private (int? Plot, StreetControl? Control) pressed;
    private (int? Plot, StreetControl? Control) hovered;

    public int? Hovered => hovered.Plot;
    public StreetControl? HoveredControl => hovered.Control;
    public StreetControl? PressedControl => pressed.Control;
    public StreetHud? Hud { get; private set; }
    public IntPtr InputWindow => world is not null ? window : IntPtr.Zero;

    public bool Show(DesktopHost host, SceneLayout sceneLayout, WorldView city, Coins wallet, IntPtr instance)
    {
        IntPtr iconParent = Native.GetParent(host.Icons);
        if (iconParent == IntPtr.Zero || !Native.IsWindowVisible(host.Icons))
            return false;
        if (window == IntPtr.Zero || !Native.IsWindow(window) || parent != iconParent)
        {
            Dispose();
            var windowClass = new Native.WNDCLASSEX
            {
                Size = (uint)Marshal.SizeOf<Native.WNDCLASSEX>(),
                WindowProc = Marshal.GetFunctionPointerForDelegate(Procedure),
                Instance = instance,
                Cursor = Native.LoadCursor(IntPtr.Zero, new IntPtr(HandCursor)),
                ClassName = ClassName
            };
            if (Native.RegisterClassEx(ref windowClass) == 0 &&
                Marshal.GetLastWin32Error() != Native.ERROR_CLASS_ALREADY_EXISTS)
                return false;
            owner = this;
            window = Native.CreateWindowEx(Native.WS_EX_LAYERED | Native.WS_EX_NOACTIVATE, ClassName,
                "PitoRealm · City controls", Native.WS_CHILD, 0, 0, 1, 1, iconParent, IntPtr.Zero, instance, IntPtr.Zero);
            if (window == IntPtr.Zero || !Native.SetLayeredWindowAttributes(window, 0, 1, Native.LWA_ALPHA))
                return false;
            parent = iconParent;
        }

        world = city;
        layout = sceneLayout;
        var hudKey = (layout.LogicalWidth, wallet);
        if (hudLayout != hudKey)
        {
            Hud = new StreetHud(hudKey.LogicalWidth, wallet);
            hudLayout = hudKey;
        }
        int width = layout.Width;
        var position = new Native.POINT { X = layout.X, Y = layout.Y };
        Native.MapWindowPoints(host.Parent, parent, ref position, 1);
        IntPtr beforeIcons = Native.GetWindow(host.Icons, Native.GW_HWNDPREV);
        int height = layout.Height;
        var next = (host.Icons, position.X, position.Y, width, height);
        if (bounds == next && beforeIcons == window && Native.IsWindowVisible(window))
            return true;
        uint flags = Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW;
        if (beforeIcons == window)
            flags |= Native.SWP_NOZORDER;
        if (width <= 0 || !Native.SetWindowPos(window, beforeIcons, position.X, position.Y, width, height, flags) ||
            Native.GetWindow(window, Native.GW_HWNDNEXT) != host.Icons)
            return false;
        bounds = next;
        return true;
    }

    public void Hide()
    {
        world = null;
        bounds = null;
        hovered = pressed = default;
        Hud = null;
        hudLayout = null;
        if (window != IntPtr.Zero && Native.IsWindowVisible(window))
            Native.ShowWindow(window, Native.SW_HIDE);
    }

    private (int? Plot, StreetControl? Control) Hit(IntPtr lParam)
    {
        if (world is null)
            return default;
        int physicalX = (short)((long)lParam & 0xFFFF);
        int physicalY = (short)(((long)lParam >> 16) & 0xFFFF);
        if ((uint)physicalX >= (uint)layout.Width || (uint)physicalY >= (uint)layout.Height)
            return default;
        int logicalX = layout.LogicalX(physicalX);
        if (Hud?.Hit(logicalX, physicalY / layout.Scale) is { } control)
            return (null, control);
        int first = CityPainter.PlotBounds(layout.LogicalWidth, world, 0).Left;
        int plot = CityPainter.PlotAt(layout.LogicalWidth, world, logicalX)
            ?? (logicalX < first ? 0 : Math.Min(world.OwnedPlots, world.PlotLimit - 1));
        return (plot, null);
    }

    private void Hover((int? Plot, StreetControl? Control) hit)
    {
        if (hovered == hit)
            return;
        hovered = hit;
        redraw();
    }

    private static IntPtr WindowProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (owner is not { } picker)
            return Native.DefWindowProc(hwnd, message, wParam, lParam);
        switch (message)
        {
            case Native.WM_MOUSEACTIVATE:
                return Native.MA_NOACTIVATE;
            case Native.WM_LBUTTONDOWN:
                picker.pressed = picker.Hit(lParam);
                if (picker.PressedControl.HasValue)
                    picker.Redraw();
                return IntPtr.Zero;
            case Native.WM_LBUTTONUP:
                var hit = picker.Hit(lParam);
                if (hit == picker.pressed)
                {
                    if (hit.Plot is int selected)
                        picker.selectPlot(selected);
                    else if (hit.Control is { } control)
                        picker.ActivateControl(control);
                }
                if (picker.PressedControl.HasValue)
                    picker.Redraw();
                picker.pressed = default;
                return IntPtr.Zero;
            case Native.WM_MOUSEMOVE:
                var track = new Native.TRACKMOUSEEVENT
                {
                    Size = (uint)Marshal.SizeOf<Native.TRACKMOUSEEVENT>(),
                    Flags = Native.TME_LEAVE,
                    Hwnd = hwnd
                };
                if (picker.hovered == default)
                    Native.TrackMouseEvent(ref track);
                picker.Hover(picker.Hit(lParam));
                return IntPtr.Zero;
            case Native.WM_MOUSELEAVE:
                picker.pressed = default;
                picker.Hover(default);
                return IntPtr.Zero;
            case Native.WM_PAINT:
                IntPtr dc = Native.BeginPaint(hwnd, out Native.PAINTSTRUCT paint);
                try
                {
                    // A layered surface with nonzero alpha receives mouse messages and
                    // lets the city and desktop icons remain visible through it.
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

    private void Redraw() => redraw();
    private void ActivateControl(StreetControl control) => activate(control);

    public void Dispose()
    {
        Hide();
        if (window != IntPtr.Zero && Native.IsWindow(window))
            Native.DestroyWindow(window);
        window = IntPtr.Zero;
        parent = IntPtr.Zero;
        if (owner == this)
            owner = null;
    }
}
