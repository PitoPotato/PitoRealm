using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using PitoRealm.Core;
using PitoRealm.Desktop;
using PitoRealm.Desktop.Daily;
using PitoRealm.Desktop.Panel;

/// <summary>Start with Windows, daily backups, the window-title focus guard and the next-reward hint.</summary>
internal static class DailyChecks
{
    public static void Run(string testRoot)
    {
        Backups(testRoot);
        Startup();
        FocusTitles(testRoot);
        NextReward();
        Launch();
        Console.WriteLine("PASS daily backups, Start with Windows, window-title focus guard, next reward and toast relaunch");
    }

    private static void Backups(string testRoot)
    {
        string database = Path.Combine(testRoot, "daily", "city.db");
        var options = DemoSave.Options(CityProfile.Test) with { DatabasePath = database };
        DemoSave.EnsureCreated(options, CityProfile.Test);
        string folder = SaveBackups.FolderFor(database);
        Directory.CreateDirectory(folder);
        // A copy the player made by hand and another save's backup must survive pruning.
        string manual = Path.Combine(folder, "before-update.db");
        string otherSave = Path.Combine(folder, "other-2026-01-01.db");
        File.WriteAllText(manual, "manual");
        File.WriteAllText(otherSave, "other");

        using (var game = new GameService(options))
        {
            var start = new DateOnly(2026, 12, 1);
            Check(SaveBackups.IsDue(database, start), "a backup is due on a day without one");
            for (int day = 0; day < 9; day++)
                SaveBackups.Create(database, start.AddDays(day), path => game.BackupAsync(path).GetAwaiter().GetResult());
            var kept = SaveBackups.List(database);
            Check(kept.Count == SaveBackups.Keep, $"keeps {SaveBackups.Keep} daily copies, found {kept.Count}");
            Check(kept[0].Day == start.AddDays(8) && kept[^1].Day == start.AddDays(2), "keeps the newest days");
            Check(!SaveBackups.IsDue(database, start.AddDays(8)), "no second backup on the same day");
            // Backing up again on the same day replaces that day's copy.
            SaveBackups.Create(database, start.AddDays(8), path => game.BackupAsync(path).GetAwaiter().GetResult());
            Check(SaveBackups.List(database).Count == SaveBackups.Keep, "a repeated backup replaces today's copy");
            Check(!Directory.EnumerateFiles(folder, "*.tmp").Any(), "no temporary files remain");
        }
        Check(File.Exists(manual) && File.Exists(otherSave), "pruning leaves other files alone");

        using var copy = new PitoRealmEngine(options with { DatabasePath = SaveBackups.List(database)[0].Path });
        Check(copy.GetSnapshot().World is not null, "a daily copy opens as a city");
    }

    private static void Startup()
    {
        Check(StartupRegistration.ExecutableOf(@"""C:\Games\Pito Realm\PitoRealm.Desktop.exe"" --background") ==
              @"C:\Games\Pito Realm\PitoRealm.Desktop.exe", "reads a quoted Run command");
        Check(StartupRegistration.ExecutableOf(@"C:\Pito\PitoRealm.Desktop.exe --background") == @"C:\Pito\PitoRealm.Desktop.exe",
            "reads an unquoted Run command");
        Check(StartupRegistration.ExecutableOf("  ") is null, "an empty Run command has no executable");

        // A private key stands in for the Run key so the test never changes what starts with Windows.
        string key = $@"Software\PitoRealm.Tests\Run-{Guid.NewGuid():N}";
        var startup = new StartupRegistration(key);
        string executable = @"C:\Pito Realm\PitoRealm.Desktop.exe";
        try
        {
            Check(startup.Read(executable) == StartupState.Off, "starts off");
            startup.Enable(executable);
            Check(startup.ReadCommand() == @"""C:\Pito Realm\PitoRealm.Desktop.exe"" --background", "registers a background launch");
            Check(startup.Read(executable) == StartupState.On, "reports on for this copy");
            Check(startup.Read(@"D:\Other\PitoRealm.Desktop.exe") == StartupState.OtherCopy, "notices another copy");
            startup.Disable();
            startup.Disable();
            Check(startup.Read(executable) == StartupState.Off, "turns off and stays off");
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\PitoRealm.Tests", throwOnMissingSubKey: false);
        }
    }

    private static void FocusTitles(string testRoot)
    {
        string[] titles = FocusGuardSettings.ParseTitles("LQDOJ, Codeforces\nlqdoj; x ;  ");
        Check(titles.SequenceEqual(["LQDOJ", "Codeforces"]), "titles are trimmed, deduplicated and need two letters");
        Check(FocusGuardSettings.Allows("Bài A - LQDOJ: Le Quy Don Online Judge - Google Chrome", titles), "a study tab is allowed");
        Check(!FocusGuardSettings.Allows("YouTube - Google Chrome", titles), "another tab is not");
        Check(!FocusGuardSettings.Allows(null, titles), "a window without a title is not");

        // A study.json written before titles existed still loads.
        string database = Path.Combine(testRoot, "guard", "city.db");
        Directory.CreateDirectory(Path.GetDirectoryName(database)!);
        File.WriteAllText(Path.ChangeExtension(database, ".study.json"),
            """{"Enabled":true,"IncludeBrowsers":true,"Apps":["cs2.exe"],"AwayMinutes":5}""");
        var guard = new FocusGuard(database);
        Check(guard.Settings.Titles.Length == 0 && guard.Settings.Apps.SequenceEqual(["cs2"]), "old guard settings load");
        guard.Save(guard.Settings with { AllowedTitles = titles });
        var reloaded = new FocusGuard(database);
        Check(reloaded.Settings.Titles.SequenceEqual(titles), "allowed titles are saved");
        Check(JsonSerializer.Deserialize<FocusGuardSettings>(File.ReadAllText(Path.ChangeExtension(database, ".study.json")))!
            .AllowedTitles!.Length == 2, "titles are stored in study.json");
    }

    private static void NextReward()
    {
        Check(StudyTimerDisplay.NextReward(25 * 60_000L, null) == " · 1 copper in 5 min", "first copper");
        Check(StudyTimerDisplay.NextReward(30 * 60_000L, null) == " · 1 silver in 30 min", "silver after copper");
        Check(StudyTimerDisplay.NextReward(59 * 60_000L + 1, null) == " · 1 silver in 1 min", "rounds up the last minute");
        Check(StudyTimerDisplay.NextReward(170 * 60_000L, null) == " · 1 gold in 10 min", "gold at three hours");
        Check(StudyTimerDisplay.NextReward(40 * 60_000L, 60) == " · 1 silver in 20 min", "within a countdown");
        Check(StudyTimerDisplay.NextReward(40 * 60_000L, 45) == "", "nothing past the end of a countdown");
        Check(StudyTimerDisplay.NextReward(Rules.MaximumFocusMinutes * 60_000L, null) == "", "nothing past the maximum");
    }

    private static void Launch()
    {
        LaunchOptions options = LaunchOptions.Parse([Notifier.ActivationArgument]);
        Check(options.Background && options.Profile == CityProfile.Live, "a toast relaunch starts in the background");
    }

    private static void Check(bool condition, string what)
    {
        if (!condition)
            throw new InvalidDataException($"Daily check failed: {what}.");
    }
}
