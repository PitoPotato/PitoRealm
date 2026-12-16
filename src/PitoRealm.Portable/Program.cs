using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PitoRealm.Core;
using PitoRealm.Desktop;

namespace PitoRealm.Portable;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            App.Launch = LaunchOptions.Parse(args);
            return AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}

internal sealed record LaunchOptions(EngineOptions Engine, CityProfile Profile, bool Mini, bool Smoke)
{
    public static LaunchOptions Parse(string[] args)
    {
        string? database = null;
        CityProfile profile = CityProfile.Live;
        bool mini = false;
        bool smoke = false;
        for (int index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--db" when index + 1 < args.Length:
                    database = Path.GetFullPath(args[++index]);
                    break;
                case "--demo" when profile == CityProfile.Live:
                    profile = CityProfile.SmallDemo;
                    break;
                case "--demo-large" when profile == CityProfile.Live:
                    profile = CityProfile.LargeDemo;
                    break;
                case "--mini-timer":
                    mini = true;
                    break;
                case "--smoke-test":
                    smoke = true;
                    break;
                default:
                    throw new ArgumentException($"Unknown or incomplete option: {args[index]}");
            }
        }

        if (database is not null && profile != CityProfile.Live || smoke && (database is null || File.Exists(database)))
            throw new ArgumentException("Choose one city. A smoke test requires a new database supplied with --db.");

        EngineOptions engine = profile == CityProfile.Live ? EngineOptions.ForLocalUser() : DemoSave.Options(profile);
        if (database is not null)
            engine = engine with { DatabasePath = database };
        return new(engine with { EnableStudyTracking = true, ImportStudyHistory = profile == CityProfile.Live },
            profile, mini, smoke);
    }
}

internal sealed class App : Application
{
    public static LaunchOptions Launch { get; set; } = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            try
            {
                desktop.MainWindow = new MainWindow(Launch, desktop.Shutdown);
            }
            catch (Exception error) when (!Launch.Smoke)
            {
                desktop.MainWindow = new Window
                {
                    Title = "PitoRealm",
                    Width = 580,
                    SizeToContent = SizeToContent.Height,
                    Content = new TextBlock
                    {
                        Margin = new Thickness(24),
                        TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                        Text = $"PitoRealm could not open the city.\n\n{error.Message}"
                    }
                };
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
