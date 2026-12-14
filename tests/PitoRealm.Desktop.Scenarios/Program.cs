using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Core;
using PitoRealm.Desktop;
using PitoRealm.Desktop.Panel;
using PitoRealm.Desktop.Scene;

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
            DailyChecks.Run(testRoot);
            PreviewBaseline.Check(updateBaselines, output);
        }
        finally
        {
            Directory.Delete(testRoot, true);
            app.Shutdown();
        }
    }
    private static void Save(BitmapSource frame, string path)
    {
        using var file=File.Create(path);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(frame));
        encoder.Save(file);
    }
}
