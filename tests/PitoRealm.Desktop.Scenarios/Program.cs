using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Core;
using PitoRealm.Desktop;
using PitoRealm.Desktop.Panel;
using PitoRealm.Desktop.Scene;
using PitoRealm.Desktop.Wallpaper;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        bool updateBaselines = args.Contains("--update-baselines");
        args = args.Where(arg => arg != "--update-baselines").ToArray();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        string testRoot = Directory.CreateTempSubdirectory("PitoRealm-ui-").FullName;
        string? output = args.Length == 0 ? null : Directory.CreateDirectory(args[0]).FullName;
        try
        {
            foreach (var profile in new[] { CityProfile.SmallDemo, CityProfile.Test })
            {
                var options = DemoSave.Options(profile) with { DatabasePath = Path.Combine(testRoot, $"{profile}.db") };
                DemoSave.EnsureCreated(options, profile);
                using var game = new GameService(options);
                var city = game.RefreshAsync(false).GetAwaiter().GetResult();
                var w = city.World!;
                if (w.Food.Hungry || w.Garage.DisplayOrder.Count < 1 || w.Population == 0)
                    throw new InvalidDataException("Demo is not playable.");
                var panel = new WorldPanel(game, "PitoRealm", true);
                panel.Apply(city);
                var tabs = (TabControl)panel.FindName("WorldTabs");
                foreach (int width in new[] { 440, 850 })
                {
                    foreach (int index in new[] { 0, 1, 2, 3, 5 })
                    {
                        tabs.SelectedIndex = index;
                        panel.Measure(new Size(width, 620));
                        panel.Arrange(new Rect(0,0,width,620));
                        panel.UpdateLayout();
                        if (index == 1)
                        {
                            var strip = (WrapPanel)panel.FindName("GarageStrip");
                            var car = (Button)strip.Children[(int)w.Era];
                            car.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            var scroll = (ScrollViewer)panel.FindName("ResidentScroll");
                            scroll.ScrollToBottom();
                            panel.UpdateLayout();
                        }
                        if (output is not null && profile == CityProfile.Test)
                        {
                            var frame = new RenderTargetBitmap(width,620,96,96,PixelFormats.Pbgra32);
                            frame.Render(panel);
                            Save(frame, Path.Combine(output, $"panel-{index}-{width}.png"));
                        }
                    }
                }
                if (profile == CityProfile.Test)
                {
                    var starved = w.Food with { Stored = 0, Potential = 0, Counting = true,
                        RescueTicks = TimeSpan.FromHours(3).Ticks };
                    panel.Apply(city with { World = w with { Food = starved } });
                    tabs.SelectedIndex = 2;
                    panel.Measure(new Size(850, 620));
                    panel.Arrange(new Rect(0, 0, 850, 620));
                    panel.UpdateLayout();
                    var alert = (Button)panel.FindName("FoodAlert");
                    var message = (TextBlock)panel.FindName("FoodForecast");
                    if (alert.Visibility != Visibility.Visible || !message.Text.Contains("02:00:00") ||
                        !message.Text.Contains("11 of 102"))
                        throw new InvalidDataException("Missing food rescue warning.");
                    if (output is not null)
                    {
                        var frame = new RenderTargetBitmap(850, 620, 96, 96, PixelFormats.Pbgra32);
                        frame.Render(panel);
                        Save(frame, Path.Combine(output, "rescue.png"));
                    }
                }
                var painter = new CityPainter();
                foreach(int width in new[]{480, 768})
                {
                    for(int i=0;i<800;i++)
                        painter.Paint(city, width, TimeSpan.FromMilliseconds(i*100));
                    painter.Paint(city, width, TimeSpan.Zero);
                }
                Console.WriteLine($"PASS {profile} · {w.Era} · {w.Population} residents · {w.Garage.Vehicles.Count} vehicles");
            }

            var sheet = new PixelCanvas(7*38, 98);
            var render = new CityPainter();
            for (int i=0;i<7;i++)
            {
                var rule=FoodRules.For((Era)i);
                foreach(var (id,y) in new[]{(rule.FarmId,32),(rule.StoreId,64)})
                {
                    var building = new BuildingView(id,id,0,1,0,0,PitoRealm.Core.Condition.Intact,true,null,null);
                    render.PaintWorldBuilding(sheet,building,i*38,38,y,true);
                    if(!Enumerable.Range(i*38,38).Any(x=>sheet.Get(x,y-1)!=0)) throw new Exception(id);
                }
                var car=CityPainter.VehiclePortrait((Era)i,i%3,2);
                if (car.Pixels.Count(value => value != 0) < 20)
                    throw new InvalidDataException($"Missing garage art for {(Era)i}");
                for(int x=0;x<car.Width;x++)
                    for(int y=0;y<car.Height;y++) sheet.Set(i*38+8+x,75+y,car.Get(x,y));
            }
            if(output is not null)
            {
                int width=sheet.Width*4, height=sheet.Height*4;
                var pixels = new uint[width*height];
                for(int y=0;y<height;y++)
                    for(int x=0;x<width;x++)
                        pixels[y*width+x]=sheet.Get(x/4,y/4) is > 0 and var c ? c : 0xFF1B2C35;
                Save(BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,pixels,width*4), Path.Combine(output,"collection.png"));
            }
            if (args.Length > 1)
            {
                var options = DemoSave.Options(CityProfile.LargeDemo) with { DatabasePath = Path.GetFullPath(args[1]) };
                if (File.Exists(options.DatabasePath)) throw new IOException("Choose a new file for the preview city.");
                DemoSave.EnsureCreated(options, CityProfile.LargeDemo);
                using var check = new PitoRealmEngine(options with { EnableStudyTracking = true, ImportStudyHistory = true });
                if (check.GetSnapshot().World?.Advancement is not { Ready: true })
                    throw new InvalidDataException("Preview city not ready to advance.");
            }
            Console.WriteLine("PASS rescue countdown, all seven garage models and 14 food buildings");
            CheckOcclusion();
            DailyChecks.Run(testRoot);
            var now = DateTimeOffset.UtcNow;
            FocusView Ended(TimeSpan ago) => new("f", 30, FocusStatus.Completed, now - ago - TimeSpan.FromMinutes(30),
                now - ago, 0, 0, Currency.Copper);
            if (!StudyTimerPanel.IsFreshResult(Ended(TimeSpan.FromHours(2)), now - TimeSpan.FromHours(3), now) ||
                StudyTimerPanel.IsFreshResult(Ended(TimeSpan.FromHours(2)), now - TimeSpan.FromMinutes(1), now) ||
                !StudyTimerPanel.IsFreshResult(Ended(TimeSpan.FromMinutes(5)), now - TimeSpan.FromMinutes(1), now) ||
                StudyTimerPanel.IsFreshResult(null, now, now))
                throw new InvalidDataException("The Timer tab shows an old session's result as new.");
            if (Text.Duration(20_000) != "under 1 min" || Text.Duration(0) != "0 min")
                throw new InvalidDataException("A session under a minute reads as 0 min.");
            Console.WriteLine("PASS the Timer tab hides results of old sessions");
            // 16 gold, 59 silver: 3 silver short, which one gold covers at 4 silver a gold.
            var wallet = new Coins(Copper: 98, Silver: 59, Gold: 16);
            if (Text.Shortfall(wallet, new Coins(10, 62, 3)) != "Need 3 more silver · exchange in Wallet" ||
                Text.Shortfall(wallet, new Coins(Gold: 20)) != "Need 4 more gold" ||
                Text.Shortfall(wallet, new Coins(6, 10, 2)) is not null ||
                !Text.CoveredByExchange(new Coins(0, 0, 1), new Coins(Copper: 12)) ||
                Text.CoveredByExchange(new Coins(0, 0, 1), new Coins(Copper: 13)))
                throw new InvalidDataException("Build cards misreport what the wallet lacks.");
            Console.WriteLine("PASS build cards say what the wallet lacks and whether an exchange covers it");
            PreviewBaseline.Check(updateBaselines, output);
        }
        finally
        {
            Directory.Delete(testRoot, true);
            app.Shutdown();
        }
    }
    private static void CheckOcclusion()
    {
        static Native.RECT Box(int left, int top, int right, int bottom) =>
            new() { Left = left, Top = top, Right = right, Bottom = bottom };
        var strip = Box(0, 952, 1920, 1032);
        void Expect(bool actual, bool expected, string scene)
        {
            if (actual != expected)
                throw new InvalidDataException($"Strip occlusion: {scene} should {(expected ? "" : "not ")}hide the strip.");
        }

        Expect(StripOcclusion.Hides(strip, [Box(0, 0, 1920, 1032)]), true, "a maximized window");
        Expect(StripOcclusion.Hides(strip, [Box(0, 0, 960, 1032), Box(960, 0, 1920, 1032)]), true, "two snapped halves");
        Expect(StripOcclusion.Hides(strip, [Box(0, 0, 640, 1032), Box(640, 516, 1920, 1032), Box(1280, 0, 1920, 516)]), true,
            "a three-window layout");
        Expect(StripOcclusion.Hides(strip, [Box(0, 0, 959, 1032), Box(961, 0, 1920, 1032)]), true, "halves with a hairline seam");
        Expect(StripOcclusion.Hides(strip, [Box(0, 0, 960, 1032)]), false, "one half");
        Expect(StripOcclusion.Hides(strip, [Box(0, 0, 1920, 1000)]), false, "a window above the strip's lower rows");
        Expect(StripOcclusion.Hides(strip, [Box(0, 0, 900, 1032), Box(1000, 0, 1920, 1032)]), false,
            "two windows with a 100 px gap");
        Expect(StripOcclusion.Hides(strip, []), false, "an empty desktop");
        // The first cover removes columns 100-200 entirely; the second adds columns 200-300 down to y 1000.
        long visible = StripOcclusion.VisibleArea(strip, [Box(100, 900, 200, 2000), Box(150, 0, 300, 1000)]);
        if (visible != 1920L * 80 - 100 * 80 - 100 * 48)
            throw new InvalidDataException($"Strip occlusion: overlapping covers left {visible} px visible.");

        const int framed = 0x00C00000 | 0x00040000, popup = unchecked((int)0x80000000);
        const int layered = 0x00080000, clickThrough = 0x00000020, composition = 0x00200000;
        void Opaque(bool expected, string kind, int style, int extended, (byte, uint)? attributes = null)
        {
            if (StripOcclusion.LooksOpaque(style, extended, attributes) != expected)
                throw new InvalidDataException($"Strip occlusion: a {kind} should {(expected ? "" : "not ")}count as opaque.");
        }
        Opaque(true, "classic window", framed, 0);
        Opaque(true, "Chromium browser window", framed, composition);
        Opaque(true, "Electron window with full layered alpha", framed, layered | composition, (255, 2));
        Opaque(false, "frameless composition overlay", popup, composition);
        Opaque(false, "click-through overlay", popup, layered | clickThrough, (0, 2));
        Opaque(false, "half-transparent window", framed, layered, (128, 2));
        Opaque(false, "color-keyed window", framed, layered, (255, 3));
        Opaque(false, "per-pixel-alpha window", framed, layered);
        Console.WriteLine("PASS strip occlusion: snapped and stacked windows hide the strip, overlays do not");
    }

    private static void Save(BitmapSource frame, string path)
    {
        using var file=File.Create(path);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(frame));
        encoder.Save(file);
    }
}
