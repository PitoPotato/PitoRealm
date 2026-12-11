using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using PitoRealm.Core;
using PitoRealm.Desktop.Panel;
using PitoRealm.Desktop.Wallpaper;
using Forms = System.Windows.Forms;

namespace PitoRealm.Desktop;

/// <summary>The notification-area icon: the way in to the panel while the city sits under every window.</summary>
internal sealed class TrayIcon : IDisposable
{
    private const string IconResource = "PitoRealm.Desktop.Assets.PitoRealm.ico";
    private static readonly Lazy<BitmapSource> WindowImage = new(LoadWindowIcon);

    private readonly Forms.NotifyIcon icon;
    private readonly Forms.ToolStripMenuItem stripItem;
    private readonly System.Drawing.Icon image;
    private const uint PrivateFont = 0x10;
    private readonly System.Drawing.Font menuFont;
    private readonly string? registeredFont;
    private readonly Forms.ToolStripMenuItem monitorMenu;
    private readonly Action<StripPlacement> changePlacement;
    private readonly string appName;
    private StripPlacement placement;

    public TrayIcon(Action openPanel, StripPlacement placement, Action<StripPlacement> changePlacement, Action exit,
        string appName, CityProfile profile, Action<CityProfile>? switchMode, Action? showStudy, Action? showStudyMini, Action? showSettings)
    {
        this.placement = placement;
        this.changePlacement = changePlacement;
        this.appName = appName;
        using (Stream source = OpenIcon())
            image = new System.Drawing.Icon(source, Forms.SystemInformation.SmallIconSize);

        if (PanelFonts.LocalLexendFile is { } lexend && AddFontResourceEx(lexend, PrivateFont, IntPtr.Zero) > 0)
            registeredFont = lexend;
        menuFont = new System.Drawing.Font("Lexend", 9);
        var menu = new Forms.ContextMenuStrip { Font = menuFont };
        menu.Items.Add("Open city panel", null, (_, _) => openPanel());
        if (showStudy is not null)
            menu.Items.Add("Open study dashboard", null, (_, _) => showStudy());
        if (showStudyMini is not null)
            menu.Items.Add("Mini study timer", null, (_, _) => showStudyMini());
        if (showSettings is not null)
            menu.Items.Add("Settings", null, (_, _) => showSettings());
        stripItem = new Forms.ToolStripMenuItem("Hide city strip", null, (_, _) => Change(this.placement with { Hidden = !this.placement.Hidden }));
        menu.Items.Add(stripItem);
        monitorMenu = new Forms.ToolStripMenuItem("Display");
        menu.Items.Add(monitorMenu);
        menu.Items.Add(new Forms.ToolStripSeparator());
        if (switchMode is not null)
        {
            var profiles = new Forms.ToolStripMenuItem("Switch city");
            (CityProfile Profile, string Label)[] cities =
            [
                (CityProfile.Live, "Live city"),
                (CityProfile.SmallDemo, "Small demo"),
                (CityProfile.LargeDemo, "Large demo"),
                (CityProfile.Test, "Test")
            ];
            foreach (var city in cities)
            {
                bool selected = city.Profile == profile;
                profiles.DropDownItems.Add(new Forms.ToolStripMenuItem(city.Label, null, (_, _) => switchMode(city.Profile))
                {
                    Checked = selected,
                    Enabled = !selected
                });
            }
            menu.Items.Add(profiles);
        }
        menu.Items.Add($"Exit {appName}", null, (_, _) => exit());

        icon = new Forms.NotifyIcon
        {
            Icon = image,
            Text = appName,
            ContextMenuStrip = menu,
            Visible = true
        };
        // Monitors can be plugged in or out while the app runs, so the list is built each time the menu opens.
        menu.Opening += (_, _) => RefreshMenu();
        RefreshMenu();
        icon.MouseClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left)
                openPanel();
        };
    }

    /// <summary>The same art for the panel's title bar.</summary>
    public static BitmapSource WindowIcon() => WindowImage.Value;

    private static BitmapSource LoadWindowIcon()
    {
        using Stream source = OpenIcon();
        var decoder = new IconBitmapDecoder(source, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        BitmapFrame frame = decoder.Frames.First(frame => frame.PixelWidth == 32);
        frame.Freeze();
        return frame;
    }

    private static Stream OpenIcon() => typeof(TrayIcon).Assembly.GetManifestResourceStream(IconResource)
        ?? throw new InvalidDataException($"Missing app icon: {IconResource}");

    private void Change(StripPlacement next) => changePlacement(next);

    public void SetPlacement(StripPlacement next)
    {
        if (placement == next)
            return;
        placement = next;
        RefreshMenu();
    }

    private void RefreshMenu()
    {
        stripItem.Text = placement.Hidden ? "Show city strip" : "Hide city strip";
        IReadOnlyList<Display> displays = Display.List();
        Display? current = Display.Find(placement.Monitor);
        foreach (Forms.ToolStripItem old in monitorMenu.DropDownItems.Cast<Forms.ToolStripItem>().ToList())
            old.Dispose();
        monitorMenu.DropDownItems.Clear();
        for (int index = 0; index < displays.Count; index++)
        {
            Display display = displays[index];
            string label = $"Display {display.Number} · {display.Width}×{display.Height}" + (display.Primary ? " · Primary" : "");
            monitorMenu.DropDownItems.Add(new Forms.ToolStripMenuItem(label, null,
                (_, _) => Change(placement with { Monitor = display.Device }))
            {
                Checked = display.Device == current?.Device
            });
        }
        monitorMenu.Enabled = displays.Count > 1;
    }

    public void Update(CitySnapshot snapshot)
    {
        string text = snapshot.ActiveFocus is { StudyBreak.AwaitingResume: true }
            ? $"{appName} · break ended, waiting to resume"
            : snapshot.ActiveFocus is { StudyBreak: { IsResting: true } rest }
            ? $"{appName} · break {Text.Clock(rest.RemainingMilliseconds)}"
            : snapshot.ActiveFocus is { } focus
            ? $"{appName} · {(focus.GuardPaused ? "paused" : focus.IsStopwatch ? "studied" : "remaining")} {Text.Clock(focus.ClockMilliseconds)}"
            : $"{appName} · {Text.Wallet(snapshot.Wallet)}";
        if (icon.Text != text)
            icon.Text = text.Length > 120 ? text[..120] : text;
    }

    public void Notify(string title, string message) =>
        icon.ShowBalloonTip(5000, title, message, Forms.ToolTipIcon.None);

    public void Dispose()
    {
        icon.Visible = false;
        icon.ContextMenuStrip?.Dispose();
        icon.Dispose();
        menuFont.Dispose();
        if (registeredFont is not null)
            RemoveFontResourceEx(registeredFont, PrivateFont, IntPtr.Zero);
        image.Dispose();
    }

    [DllImport("gdi32.dll", EntryPoint = "AddFontResourceExW", CharSet = CharSet.Unicode)]
    private static extern int AddFontResourceEx(string filename, uint flags, IntPtr reserved);

    [DllImport("gdi32.dll", EntryPoint = "RemoveFontResourceExW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveFontResourceEx(string filename, uint flags, IntPtr reserved);
}
