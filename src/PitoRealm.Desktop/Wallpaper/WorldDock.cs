using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using PitoRealm.Core;
using PitoRealm.Desktop.Panel;
using PitoRealm.Desktop.Scene;

namespace PitoRealm.Desktop.Wallpaper;

/// <summary>The city inspector opens as a WPF popup above the wallpaper strip.</summary>
internal sealed class WorldDock : IDisposable
{
    private const int Width = 952;
    private const int Height = 550;
    private const int SettingsWidth = 880;
    private const int SettingsHeight = 336;
    private const int Inset = 12;

    private readonly WorldPanel cityPanel;
    private readonly DisplaySettingsPanel settingsPanel;
    private readonly Window window;
    private readonly Action<bool, StreetSelection?> publish;
    private IntPtr hwnd;
    private StripPlacement placement = new();
    private StreetSelection? selection;
    private bool settingsOpen;
    private bool disposed;

    public WorldDock(GameService game, string title, bool allowDrills, Action<bool, StreetSelection?> publish,
        Action<StripPlacement> changePlacement)
    {
        this.publish = publish;
        cityPanel = new WorldPanel(game, title, allowDrills, Hide);
        settingsPanel = new DisplaySettingsPanel(game, changePlacement, BackToCity, Hide);
        window = new Window
        {
            Title = "PitoRealm · City panel",
            Icon = TrayIcon.WindowIcon(),
            Width = Width,
            Height = Height,
            WindowStyle = WindowStyle.None,
            WindowStartupLocation = WindowStartupLocation.Manual,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            Topmost = true,
            UseLayoutRounding = true,
            SnapsToDevicePixels = true,
            Background = new SolidColorBrush(Color.FromRgb(0x1B, 0x2C, 0x35)),
            Content = cityPanel
        };
        window.StateChanged += (_, _) => Publish();
        window.Deactivated += (_, _) =>
        {
            if (IsOpen)
                Hide();
        };
        window.Closing += (_, args) =>
        {
            if (disposed)
                return;
            args.Cancel = true;
            Hide();
        };
        window.KeyDown += (_, args) =>
        {
            if (args.Key != Key.Escape)
                return;
            if (settingsOpen)
                BackToCity();
            else
                Hide();
            args.Handled = true;
        };
        cityPanel.StreetSelectionChanged += value =>
        {
            selection = value;
            Publish();
        };
    }

    public bool IsOpen => window.IsVisible && window.WindowState != WindowState.Minimized;

    public void Show(StripPlacement next, CitySnapshot? city, int? plot = null, bool wallet = false)
    {
        placement = next;
        SetView(false);
        if (city is not null)
            cityPanel.Apply(city);
        if (plot is { } selected)
            cityPanel.SelectPlot(selected);
        else if (wallet)
            cityPanel.OpenWallet();
        Reveal();
    }

    public void ShowSettings(StripPlacement next, bool study = false)
    {
        placement = next;
        SetView(true);
        settingsPanel.Refresh(placement);
        settingsPanel.Open(study);
        Reveal();
    }

    public void Apply(CitySnapshot city, StripPlacement next)
    {
        if (!IsOpen)
            return;
        cityPanel.Apply(city);
        if (next != placement)
            Place(next);
    }

    public void Place(StripPlacement next)
    {
        if (settingsOpen && next != placement)
            settingsPanel.Refresh(next);
        placement = next;
        if (IsOpen)
            Position();
    }

    public void RefreshDisplays()
    {
        if (settingsOpen)
            settingsPanel.Refresh(placement);
        if (IsOpen)
            Position();
    }

    private void BackToCity()
    {
        SetView(false);
        Position();
        cityPanel.PublishStreetSelection();
    }

    private void SetView(bool settings)
    {
        if (settingsOpen == settings)
            return;
        settingsOpen = settings;
        window.Content = settings ? (object)settingsPanel : cityPanel;
        Publish();
    }

    private void Reveal()
    {
        if (!window.IsVisible)
        {
            hwnd = new WindowInteropHelper(window).EnsureHandle();
            Position();
            window.Show();
        }
        if (window.WindowState == WindowState.Minimized)
            window.WindowState = WindowState.Normal;
        Position();
        if (!window.IsActive)
            window.Activate();
        Publish();
    }

    private void Position()
    {
        if (hwnd == IntPtr.Zero || disposed || Display.Find(placement.Monitor) is not { } monitor)
            return;

        SceneLayout strip = SceneLayout.For(IntPtr.Zero, placement);
        int Pixels(double dip) => (int)Math.Round(dip * strip.DpiScale);
        Native.RECT work = monitor.Work;
        int inset = Pixels(Inset);
        int bottom = work.Bottom - (placement.Hidden ? 0 : strip.Height);
        // Fit exceptionally small work areas. Contents and tabs never determine the bounds.
        int width = Math.Min(Pixels(settingsOpen ? SettingsWidth : Width), work.Right - work.Left - 2 * inset);
        int height = Math.Min(Pixels(settingsOpen ? SettingsHeight : Height), bottom - work.Top - inset);
        if (width <= 0 || height <= 0)
            return;
        int x = work.Right - inset - width;
        int y = bottom - height;
        if (Native.GetWindowRect(hwnd, out Native.RECT bounds) &&
            bounds.Left == x && bounds.Top == y && bounds.Right == x + width && bounds.Bottom == bottom)
            return;

        Native.SetWindowPos(hwnd, IntPtr.Zero, x, y, width, height, Native.SWP_NOACTIVATE | Native.SWP_NOZORDER);
    }

    public void Hide()
    {
        window.Hide();
        Publish();
    }

    private void Publish() => publish(IsOpen, IsOpen && !settingsOpen ? selection : null);

    public void Dispose()
    {
        disposed = true;
        window.Close();
    }
}
