using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;

namespace PitoRealm.Desktop.Wallpaper;

/// <summary>
/// A layered Explorer child between the wallpaper and the other desktop layers.
/// </summary>
/// <remarks>
/// The drawing thread owns the Win32 window and its pixel buffer. It presents coalesced game snapshots
/// independently of the control sidebar.
/// </remarks>
internal sealed class SceneWindow : IDisposable
{
    private const string ClassName = "PitoRealm.Scene";
    private const uint FrameMessage = Native.WM_APP + 1;
    // Street motion is drawn at 10 fps and walkers move under 25 logical px/s, so 20 fps loses no visible step.
    private const uint IdleFrameInterval = 50;
    private const uint CombatFrameInterval = 16;
    private const uint TransparentKey = 0x00FF00FF;
    private const uint RedirectedBackdrop = 0xFF1E2C38;
    private static readonly IntPtr MotionTimer = new(1);
    private static readonly TimeSpan RetryEvery = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan RecheckEvery = TimeSpan.FromSeconds(3);
    private static readonly Native.WindowProcedure Procedure = WindowProc;
    private static int created;
    [ThreadStatic]
    private static SceneWindow? paintOwner;

    private readonly Thread thread;
    private readonly ManualResetEventSlim started = new();
    private readonly object sync = new();
    private readonly CityPainter painter = new();
    private readonly ScenePlotPicker picker;
    private readonly SceneLauncher launcher;
    private StripOcclusion? occlusion;
    private readonly string appName;
    private readonly Stopwatch animationClock = Stopwatch.StartNew();
    private (CitySnapshot City, DemoRaidCue? Raid)? pending;
    private (CitySnapshot City, DemoRaidCue? Raid)? drawn;
    private StripPlacement placement = new();
    private int placementRevision;
    private StreetSelection? streetSelection;
    private bool dockOpen;
    private bool canPresent = true;
    private string status = "Preparing city strip";
    private int posted;
    private uint threadId;
    private IntPtr instance;
    private IntPtr window;
    private DesktopHost? host;
    private SceneLayout? layout;
    private SceneLayout? preparedLayout;
    private int preparedRevision;
    private uint[]? shown;
    private Native.RECT dirty;
    private IntPtr memoryDc;
    private IntPtr bitmap;
    private IntPtr bits;
    private int bitmapWidth;
    private int bitmapHeight;
    private DateTime nextCreate;
    private DateTime nextLocate;
    private bool disposed;
    private bool covered;
    private uint frameInterval;
    private IntPtr maintenanceTimer;

    public SceneWindow(string appName, Action togglePanel)
    {
        if (Interlocked.Exchange(ref created, 1) != 0)
            throw new InvalidOperationException("Only one city strip can exist in a process.");
        thread = new Thread(Run) { IsBackground = true, Name = "PitoRealm city strip" };
        thread.SetApartmentState(ApartmentState.STA);
        this.appName = appName;
        picker = new ScenePlotPicker(plot => PlotSelected?.Invoke(plot), control => ControlSelected?.Invoke(control), Post);
        launcher = new SceneLauncher(appName, togglePanel, Post);
    }

    /// <summary>Raised on the scene thread when the rendering status changes.</summary>
    public event Action<string>? StatusChanged;

    /// <summary>Raised on the scene thread when a visible desktop plot is clicked.</summary>
    public event Action<int>? PlotSelected;
    public event Action<StreetControl>? ControlSelected;

    public string Status
    {
        get
        {
            lock (sync)
                return status;
        }
    }

    public void Start()
    {
        thread.Start();
        started.Wait();
    }

    public void Show(CitySnapshot snapshot, DemoRaidCue? raid = null)
    {
        bool present;
        lock (sync)
        {
            pending = (snapshot, raid);
            present = canPresent;
        }
        if (present)
            Post();
    }

    public void SetPresentationAvailable(bool value)
    {
        lock (sync)
            canPresent = value;
        Post();
    }

    public void SetPlacement(StripPlacement value)
    {
        lock (sync)
        {
            placement = value;
            placementRevision++;
        }
        Post();
    }

    public void SetDockState(bool open, StreetSelection? selection)
    {
        lock (sync)
        {
            if (dockOpen == open && streetSelection == selection)
                return;
            dockOpen = open;
            streetSelection = selection;
        }
        Post();
    }

    private void Post()
    {
        // Before Start there is no thread to post to; Run draws the latest state once it starts.
        if (Interlocked.Exchange(ref posted, 1) == 0 &&
            !Native.PostThreadMessage(threadId, FrameMessage, IntPtr.Zero, IntPtr.Zero))
            Interlocked.Exchange(ref posted, 0);
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        Native.PostThreadMessage(threadId, Native.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        thread.Join(TimeSpan.FromSeconds(3));
        started.Dispose();
    }

    private void Run()
    {
        threadId = Native.GetCurrentThreadId();
        instance = Native.GetModuleHandle(null);
        paintOwner = this;
        var windowClass = new Native.WNDCLASSEX
        {
            Size = (uint)Marshal.SizeOf<Native.WNDCLASSEX>(),
            WindowProc = Marshal.GetFunctionPointerForDelegate(Procedure),
            Instance = instance,
            ClassName = ClassName
        };
        if (Native.RegisterClassEx(ref windowClass) == 0 &&
            Marshal.GetLastWin32Error() != Native.ERROR_CLASS_ALREADY_EXISTS)
            SetStatus("Could not register the city strip window");

        // A thread gets a message queue on its first message call; posts made before that are lost.
        Native.PeekMessage(out _, IntPtr.Zero, 0, 0, Native.PM_NOREMOVE);
        started.Set();
        using var coverage = new StripOcclusion(Post);
        occlusion = coverage;
        try
        {
            while (Native.GetMessage(out Native.MSG message, IntPtr.Zero, 0, 0) > 0)
            {
                if (message.Hwnd == IntPtr.Zero && message.Message == FrameMessage)
                {
                    Update();
                    continue;
                }
                if (message.Hwnd == IntPtr.Zero && message.Message == Native.WM_TIMER &&
                    message.WParam == maintenanceTimer && maintenanceTimer != IntPtr.Zero)
                {
                    Update(maintenance: true);
                    continue;
                }
                Native.TranslateMessage(ref message);
                Native.DispatchMessage(ref message);
            }
        }
        finally
        {
            SetMaintenance(false);
            DestroyStrip();
            ReleaseBitmap();
            paintOwner = null;
        }
    }

    private void Update(bool maintenance = false)
    {
        if (!maintenance)
            Interlocked.Exchange(ref posted, 0);
        (CitySnapshot City, DemoRaidCue? Raid)? snapshot;
        StripPlacement wanted;
        int revision;
        bool controlsOpen;
        bool present;
        lock (sync)
        {
            snapshot = pending;
            wanted = placement;
            revision = placementRevision;
            controlsOpen = dockOpen;
            present = canPresent;
        }

        try
        {
            SetMaintenance(present && snapshot is not null);
            if (!present)
            {
                SetAnimation(0);
                occlusion?.Clear();
                return;
            }
            if (wanted.Hidden)
            {
                occlusion?.Clear();
                covered = false;
                picker.Hide();
                SetAnimation(0);
                if (window != IntPtr.Zero && Native.IsWindowVisible(window))
                    Native.ShowWindow(window, Native.SW_HIDE);
                if (snapshot is { } hiddenFrame && EnsureWindow() && host is { } hiddenDesktop)
                {
                    OrderStrip(hiddenDesktop, visible: false);
                    ShowLauncher(hiddenDesktop, PrepareLayout(hiddenDesktop.Parent, wanted, revision, maintenance), wanted,
                        hiddenFrame.City, controlsOpen);
                }
                SetStatus("City strip hidden");
                return;
            }
            if (snapshot is not { } frame || !EnsureWindow() || host is not { } desktop)
                return;

            SceneLayout next = PrepareLayout(desktop.Parent, wanted, revision, maintenance);
            bool wasCovered = covered;
            covered = occlusion?.Track(desktop.Parent, next, maintenance) == true;
            if (covered)
            {
                SetAnimation(0);
                return;
            }

            bool moved = layout != next;
            if (maintenance && !wasCovered && !moved && drawn == frame)
            {
                OrderStrip(desktop, visible: true);
                return;
            }

            if (moved && !Native.SetWindowPos(window, IntPtr.Zero, next.X, next.Y, next.Width, next.Height,
                    Native.SWP_NOZORDER | Native.SWP_NOACTIVATE))
                throw new System.ComponentModel.Win32Exception();

            if (frame.City.World is not { } world || !picker.Show(desktop, next, world, frame.City.Wallet, instance))
                picker.Hide();

            bool motion = SystemParameters.ClientAreaAnimation;
            RefreshPixels(frame.City, frame.Raid, next, moved, motion ? animationClock.Elapsed : TimeSpan.Zero);
            if (!UsesRedirectedPainting)
                PresentFrame();
            OrderStrip(desktop, visible: true);
            if (UsesRedirectedPainting)
                PresentFrame();
            ShowLauncher(desktop, next, wanted, frame.City, controlsOpen);
            drawn = frame;
            SetAnimation(!motion || !painter.HasAnimation ? 0 :
                frame.City.World?.Event?.Stage == WorldEventStage.Active ? CombatFrameInterval : IdleFrameInterval);
            if (moved && (!Native.GetWindowRect(window, out Native.RECT bounds) ||
                          bounds.Right - bounds.Left != next.Width || bounds.Bottom - bounds.Top != next.Height))
                throw new InvalidOperationException("Windows did not apply the city strip bounds.");
            SetStatus($"Wallpaper strip · {next.Width} px wide");
        }
        catch (Exception exception)
        {
            FrameFailed(exception);
        }
    }

    private SceneLayout PrepareLayout(IntPtr parent, StripPlacement wanted, int revision, bool maintenance)
    {
        if (preparedLayout is not { } current || preparedRevision != revision || maintenance)
        {
            current = SceneLayout.For(parent, wanted);
            preparedLayout = current;
            preparedRevision = revision;
        }
        return current;
    }

    private void RefreshPixels(CitySnapshot city, DemoRaidCue? raid, SceneLayout next, bool moved, TimeSpan elapsed)
    {
        uint[] frame = painter.Paint(city, next.LogicalWidth, elapsed, raid);
        StreetSelection? selection;
        bool open;
        lock (sync)
        {
            selection = streetSelection;
            open = dockOpen;
        }
        if (picker.InputWindow != IntPtr.Zero)
            painter.PaintStreetInteraction(city, picker.Hovered, selection);
        if (city.World is not null)
            painter.PaintStreetHud(city, picker.Hud, picker.HoveredControl, picker.PressedControl, open);
        WriteFrame(frame, next, moved);
        layout = next;
    }

    private void PresentFrame()
    {
        if (dirty.Right <= dirty.Left)
            return;
        if (UsesRedirectedPainting)
        {
            if (!Native.InvalidateRect(window, in dirty, false) || !Native.UpdateWindow(window))
                throw new System.ComponentModel.Win32Exception();
            dirty = default;
            return;
        }

        if (!PresentLayered())
        {
            var error = new System.ComponentModel.Win32Exception();
            throw new InvalidOperationException($"Windows could not present the translucent strip (error {error.NativeErrorCode}).", error);
        }
        dirty = default;
    }

    private unsafe bool PresentLayered()
    {
        var size = new Native.SIZE { Width = bitmapWidth, Height = bitmapHeight };
        var source = new Native.POINT();
        var blend = new Native.BLENDFUNCTION { SourceConstantAlpha = 255, AlphaFormat = Native.AC_SRC_ALPHA };
        Native.RECT changed = dirty;
        // Only the changed rectangle goes to the compositor; a whole-strip update would copy every row each frame.
        var info = new Native.UPDATELAYEREDWINDOWINFO
        {
            Size = (uint)sizeof(Native.UPDATELAYEREDWINDOWINFO),
            WindowSize = &size,
            SourceDc = memoryDc,
            Source = &source,
            Blend = &blend,
            Flags = Native.ULW_ALPHA,
            Dirty = &changed
        };
        return Native.UpdateLayeredWindowIndirect(window, in info);
    }

    private void SetMaintenance(bool enabled)
    {
        if (enabled && maintenanceTimer == IntPtr.Zero)
            maintenanceTimer = Native.SetTimer(IntPtr.Zero, IntPtr.Zero, (uint)RecheckEvery.TotalMilliseconds, IntPtr.Zero);
        else if (!enabled && maintenanceTimer != IntPtr.Zero)
        {
            Native.KillTimer(IntPtr.Zero, maintenanceTimer);
            maintenanceTimer = IntPtr.Zero;
        }
    }

    private void SetAnimation(uint interval)
    {
        if (interval == frameInterval)
            return;
        if (interval == 0)
        {
            Native.KillTimer(window, MotionTimer);
            frameInterval = 0;
        }
        else if (Native.SetTimer(window, MotionTimer, interval, IntPtr.Zero) != IntPtr.Zero)
            frameInterval = interval;
    }

    private void Animate(IntPtr hwnd)
    {
        if (frameInterval == 0 || hwnd != window || drawn is not { } frame || layout is not { } current)
            return;
        try
        {
            RefreshPixels(frame.City, frame.Raid, current, moved: false, animationClock.Elapsed);
            PresentFrame();
        }
        catch (Exception exception)
        {
            FrameFailed(exception);
        }
    }

    private void FrameFailed(Exception exception)
    {
        SetStatus($"City strip error: {exception.Message}");
        DestroyStrip();
        nextCreate = DateTime.UtcNow + RetryEvery;
    }

    private bool EnsureWindow()
    {
        DateTime now = DateTime.UtcNow;
        if (window != IntPtr.Zero && Native.IsWindow(window) && host is { } current &&
            Native.GetParent(window) == current.Parent && Native.IsWindow(current.Parent) &&
            (current.Wallpaper == IntPtr.Zero || Native.GetParent(current.Wallpaper) == current.Parent))
        {
            if (now < nextLocate)
                return true;
            nextLocate = now + RecheckEvery;
            if (DesktopLayer.Locate() == current)
                return true;
        }

        DestroyStrip();
        if (now < nextCreate)
            return false;

        if (DesktopLayer.Find() is not { } desktop)
        {
            SetStatus("Waiting for the Windows wallpaper layer");
            nextCreate = now + RetryEvery;
            return false;
        }
        window = Native.CreateWindowEx(
            Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE,
            ClassName, "PitoRealm · City strip", Native.WS_CHILD | Native.WS_DISABLED,
            0, 0, 1, 1, desktop.Parent, IntPtr.Zero, instance, IntPtr.Zero);
        if (window == IntPtr.Zero)
            throw new System.ComponentModel.Win32Exception();
        if (Native.GetParent(window) != desktop.Parent)
            throw new InvalidOperationException("Windows did not attach the strip to the wallpaper layer.");
        host = desktop;
        // Raised Progman composites redirected client paint above its wallpaper child.
        if (UsesRedirectedPainting &&
            !Native.SetLayeredWindowAttributes(window, TransparentKey, 255, Native.LWA_COLORKEY | Native.LWA_ALPHA))
            throw new System.ComponentModel.Win32Exception();
        nextLocate = now + RecheckEvery;
        return true;
    }

    private void ShowLauncher(DesktopHost desktop, SceneLayout next, StripPlacement wanted, CitySnapshot city, bool controlsOpen)
    {
        if (controlsOpen || city.World is not null && !wanted.Hidden)
        {
            launcher.Hide();
            return;
        }
        FocusView? focus = city.ActiveFocus;
        StudyBreakView? rest = focus?.StudyBreak;
        launcher.Show(desktop, window, picker.InputWindow, next, wanted.Hidden,
            focus is null ? appName : Text.Clock(rest is { IsResting: true } ? rest.RemainingMilliseconds : focus.ClockMilliseconds),
            rest?.PausesStudy == true || focus?.GuardPaused == true, instance);
    }

    private void OrderStrip(DesktopHost desktop, bool visible)
    {
        bool ordered = desktop.IsBehindDesktopLayers(window);
        if (ordered && (!visible || Native.IsWindowVisible(window)))
            return;

        IntPtr position = ordered ? IntPtr.Zero : desktop.InsertionPoint();
        if (!ordered && position == IntPtr.Zero)
            throw new InvalidOperationException("The wallpaper layer is changing.");

        uint flags = Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE;
        if (visible)
            flags |= Native.SWP_SHOWWINDOW;
        if (ordered)
            flags |= Native.SWP_NOZORDER;
        if (!Native.SetWindowPos(window, position, 0, 0, 0, 0, flags))
            throw new System.ComponentModel.Win32Exception();
        if (!desktop.IsBehindDesktopLayers(window) || visible && !Native.IsWindowVisible(window))
            throw new InvalidOperationException("Windows did not place the strip on the wallpaper layer.");
    }

    private unsafe void WriteFrame(uint[] frame, SceneLayout target, bool moved)
    {
        int scale = target.Scale;
        int width = target.Width;
        int logicalWidth = target.LogicalWidth;
        bool downsample = logicalWidth > width;
        bool full = moved || shown?.Length != frame.Length || bitmap == IntPtr.Zero;
        uint[] previous = shown is { Length: var length } && length == frame.Length ? shown : new uint[frame.Length];
        bool redirected = UsesRedirectedPainting;
        EnsureBitmap(width, target.Height);
        dirty = new Native.RECT { Left = width, Top = target.Height };
        uint* destination = (uint*)bits;
        for (int y = 0; y < CityPainter.Height; y++)
        {
            Span<uint> source = frame.AsSpan(y * logicalWidth, logicalWidth);
            Span<uint> displayed = previous.AsSpan(y * logicalWidth, logicalWidth);
            int start = 0, end = logicalWidth;
            if (!full)
            {
                if (source.SequenceEqual(displayed))
                    continue;
                while (source[start] == displayed[start])
                    start++;
                while (source[end - 1] == displayed[end - 1])
                    end--;
            }

            source[start..end].CopyTo(displayed[start..end]);
            int left = target.PhysicalX(start), right = Math.Min(width, target.PhysicalX(end));
            if (left >= right)
                continue;
            int top = y * scale;
            uint* row = destination + (long)top * width;
            if (downsample)
            {
                for (int x = left; x < right; x++)
                    row[x] = EncodePixel(source[x * logicalWidth / width], redirected);
            }
            else
            {
                for (int x = left, pixel = start; x < right; pixel++)
                {
                    uint color = EncodePixel(source[pixel], redirected);
                    for (int limit = Math.Min(x + scale, right); x < limit; x++)
                        row[x] = color;
                }
            }
            for (int copy = 1; copy < scale; copy++)
            {
                long bytes = (right - left) * sizeof(uint);
                Buffer.MemoryCopy(row + left, row + (long)copy * width + left, bytes, bytes);
            }
            dirty.Left = Math.Min(dirty.Left, left);
            dirty.Top = Math.Min(dirty.Top, top);
            dirty.Right = Math.Max(dirty.Right, right);
            dirty.Bottom = top + scale;
        }
        shown = previous;
    }

    private bool UsesRedirectedPainting => host is { } desktop && desktop.Wallpaper != IntPtr.Zero;

    private static uint EncodePixel(uint color, bool redirected)
    {
        if (!redirected)
            return Rgba.Premultiply(color);
        // The redirected surface has a single color key. Flatten partially transparent pixels.
        return color >> 24 == 0 ? TransparentKey : Rgba.Over(color, RedirectedBackdrop);
    }

    private bool CopyFrame(IntPtr dc, Native.RECT area) =>
        dc != IntPtr.Zero && memoryDc != IntPtr.Zero &&
        area.Right > area.Left && area.Bottom > area.Top &&
        Native.BitBlt(dc, area.Left, area.Top, area.Right - area.Left, area.Bottom - area.Top,
            memoryDc, area.Left, area.Top, Native.SRCCOPY);

    private void Paint(IntPtr hwnd)
    {
        IntPtr dc = Native.BeginPaint(hwnd, out Native.PAINTSTRUCT paint);
        try
        {
            CopyFrame(dc, paint.Paint);
        }
        finally
        {
            Native.EndPaint(hwnd, ref paint);
        }
    }

    private void EnsureBitmap(int width, int height)
    {
        if (bitmap != IntPtr.Zero && width == bitmapWidth && height == bitmapHeight)
            return;
        ReleaseBitmap();
        memoryDc = Native.CreateCompatibleDC(IntPtr.Zero);
        var header = new Native.BITMAPINFOHEADER
        {
            Size = (uint)Marshal.SizeOf<Native.BITMAPINFOHEADER>(),
            Width = width,
            Height = -height,
            Planes = 1,
            BitCount = 32
        };
        bitmap = Native.CreateDIBSection(memoryDc, ref header, Native.DIB_RGB_COLORS, out bits, IntPtr.Zero, 0);
        if (bitmap == IntPtr.Zero)
            throw new InvalidOperationException("Windows could not allocate the scene bitmap.");
        Native.SelectObject(memoryDc, bitmap);
        bitmapWidth = width;
        bitmapHeight = height;
    }

    private void ReleaseBitmap()
    {
        if (memoryDc != IntPtr.Zero)
            Native.DeleteDC(memoryDc);
        if (bitmap != IntPtr.Zero)
            Native.DeleteObject(bitmap);
        memoryDc = IntPtr.Zero;
        bitmap = IntPtr.Zero;
        bits = IntPtr.Zero;
    }

    private void DestroyStrip()
    {
        SetAnimation(0);
        picker.Dispose();
        launcher.Dispose();
        if (window != IntPtr.Zero && Native.IsWindow(window))
            Native.DestroyWindow(window);
        window = IntPtr.Zero;
        host = null;
        layout = null;
        preparedLayout = null;
        occlusion?.Clear();
        drawn = null;
        shown = null;
        dirty = default;
    }

    private void SetStatus(string value)
    {
        lock (sync)
        {
            if (status == value)
                return;
            status = value;
        }
        StatusChanged?.Invoke(value);
    }

    private static IntPtr WindowProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (paintOwner is { UsesRedirectedPainting: true } scene)
        {
            if (message == Native.WM_PAINT)
            {
                scene.Paint(hwnd);
                return IntPtr.Zero;
            }
            if (message == Native.WM_PRINTCLIENT && scene.CopyFrame(wParam,
                    new Native.RECT { Right = scene.bitmapWidth, Bottom = scene.bitmapHeight }))
                return IntPtr.Zero;
        }
        if (message == Native.WM_TIMER && wParam == MotionTimer && paintOwner is { } owner)
        {
            owner.Animate(hwnd);
            return IntPtr.Zero;
        }
        return message switch
        {
            Native.WM_ERASEBKGND => 1,
            Native.WM_NCHITTEST => Native.HTTRANSPARENT,
            Native.WM_MOUSEACTIVATE => Native.MA_NOACTIVATE,
            _ => Native.DefWindowProc(hwnd, message, wParam, lParam)
        };
    }
}

/// <summary>Full-width strip placement in the wallpaper parent's physical client coordinates.</summary>
internal readonly record struct SceneLayout(int X, int Y, int Width, int Height, int Scale, double DpiScale = 1)
{
    public int LogicalWidth => Math.Max(CityPainter.Width, (Width + Scale - 1) / Scale);

    public int PhysicalX(int logical) => LogicalWidth > Width
        ? (int)(((long)logical * Width + LogicalWidth - 1) / LogicalWidth)
        : logical * Scale;

    public int LogicalX(int physical) => LogicalWidth > Width ? physical * LogicalWidth / Width : physical / Scale;

    public static SceneLayout For(IntPtr parent, StripPlacement placement)
    {
        Display display = Display.Find(placement.Monitor)
                          ?? throw new InvalidOperationException("Windows did not report any monitor.");
        Native.RECT work = display.Work;
        double dip = Native.GetDpiForMonitor(display.Handle, Native.MDT_EFFECTIVE_DPI, out uint dpi, out _) == 0
            ? dpi / 96.0 : 1.0;
        int width = display.Width;
        int scale = Math.Max(1, (int)Math.Floor(Math.Min(CityPainter.StripHeightDip * dip / CityPainter.Height,
            width / (double)CityPainter.Width)));
        int height = CityPainter.Height * scale;
        var origin = new Native.POINT { X = display.Bounds.Left, Y = work.Bottom - height };
        Native.MapWindowPoints(IntPtr.Zero, parent, ref origin, 1);
        return new(origin.X, origin.Y, width, height, scale, dip);
    }
}
