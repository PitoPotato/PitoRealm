using System.Diagnostics;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

// Drives the real PitoRealm.Desktop through UI Automation, the way a player would.
// Every run uses a fresh PITOREALM_HOME, so it never touches the player's saves and can run beside the player's city.
// Usage: PitoRealm.E2E [output folder for failure screenshots]

string? output = args.Length > 0 ? Directory.CreateDirectory(args[0]).FullName : null;
string executable = Path.Combine(AppContext.BaseDirectory, "PitoRealm.Desktop.exe");
if (!File.Exists(executable))
{
    Console.Error.WriteLine($"Missing {executable}. Build tests/PitoRealm.E2E first.");
    return 2;
}

string home = Directory.CreateTempSubdirectory("PitoRealm-e2e-").FullName;
var scenarios = new (string Name, Action<Window> Run)[]
{
    ("the panel opens from a second launch and shows the city", ShowsCity),
    ("a drill starts from Incidents and ends back on the saved city", RunsDrill),
    ("a study session under one minute ends with Save & end and says it was not saved", RunsStudySession),
    ("Settings backs up the save on request and keeps Start with Windows off for a test home", BacksUpFromSettings)
};

int failures = 0;
using var automation = new UIA3Automation();
Process? app = null;
try
{
    app = Launch();
    // The app listens for "show" requests once it owns the save. Wait for that, or the second launch below
    // could win the race and become the owner itself.
    string key = @"Local\PitoRealm.Desktop." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
        Path.GetFullPath(Path.Combine(home, "test-eras", "city.db")).ToUpperInvariant())), 0, 8);
    WaitFor(() => EventWaitHandle.TryOpenExisting(key + ".show", out EventWaitHandle? ready) ? ready : null,
        "the app to own the test save", 60).Dispose();
    // A second launch of the same save asks the running app to show its panel.
    using (Process second = Launch())
        if (!second.WaitForExit(15_000))
            throw new TimeoutException("The second launch did not hand over to the running app.");

    Window window = WaitFor(() => automation.GetDesktop()
        .FindFirstChild(match => match.ByName("PitoRealm Test").And(match.ByControlType(ControlType.Window)))?.AsWindow(),
        "the PitoRealm Test window");

    foreach (var (name, run) in scenarios)
    {
        try
        {
            run(window);
            Console.WriteLine($"PASS {name}");
        }
        catch (Exception exception)
        {
            failures++;
            Console.Error.WriteLine($"FAIL {name}{Environment.NewLine}{exception}");
            if (output is not null)
            {
                string file = Path.Combine(output, $"e2e-failure-{failures}.png");
                Capture.Element(window).ToFile(file);
                Console.Error.WriteLine($"Screenshot: {file}");
            }
        }
    }
}
catch (Exception exception)
{
    // Nothing ran, so every check counts as failed.
    failures = scenarios.Length + 1;
    Console.Error.WriteLine($"FAIL could not start the app{Environment.NewLine}{exception}");
}
finally
{
    if (app is { HasExited: false })
    {
        app.Kill(entireProcessTree: true);
        app.WaitForExit(10_000);
    }
    app?.Dispose();
}

try
{
    if (failures == 0)
        CheckSavedSession();
    else if (failures <= scenarios.Length)
    {
        failures++;
        Console.Error.WriteLine("SKIP the short session stayed out of the save: an earlier check failed");
    }
}
catch (Exception exception)
{
    failures++;
    Console.Error.WriteLine($"FAIL the short session stayed out of the save{Environment.NewLine}{exception}");
}
finally
{
    SqliteConnection.ClearAllPools();
    for (int attempt = 0; attempt < 10 && Directory.Exists(home); attempt++)
    {
        try { Directory.Delete(home, recursive: true); }
        catch (IOException) { Thread.Sleep(500); }
        catch (UnauthorizedAccessException) { Thread.Sleep(500); }
    }
}

Console.WriteLine($"{scenarios.Length + 1 - failures}/{scenarios.Length + 1} end-to-end checks passed.");
return failures == 0 ? 0 : 1;

Process Launch()
{
    var start = new ProcessStartInfo(executable, "--test") { UseShellExecute = false };
    start.Environment["PITOREALM_HOME"] = home;
    return Process.Start(start) ?? throw new InvalidOperationException("Could not start PitoRealm.Desktop.");
}

void ShowsCity(Window window)
{
    Select(window, "CityPage");
    Find(window, "WorldTabs");
    Find(window, "EventTab");
}

void RunsDrill(Window window)
{
    Select(window, "CityPage");
    Select(window, "EventTab");
    Button drill = WaitFor(() => window.FindFirstDescendant(match => match.ByName("Minor attack")
        .And(match.ByControlType(ControlType.Button)))?.AsButton(), "the Minor attack drill button");
    WaitFor(() => drill.IsEnabled ? drill : null, "an enabled Minor attack drill");
    drill.Invoke();

    // Skipping to the outcome ends the attack, but the drill still runs until End drill, so its banner stays.
    Button outcome = WaitFor(() => Find(window, "FinishTestButton") is { IsOffscreen: false, IsEnabled: true } button
        ? button.AsButton() : null, "the Skip to outcome button");
    outcome.Invoke();
    WaitFor(() => outcome.IsEnabled ? null : outcome, "the drill to reach its outcome");
    WaitFor(() => Find(window, "AlertCard") is { IsOffscreen: false } banner ? banner : null,
        "the Drill in progress banner during the outcome");

    Button end = WaitFor(() => Find(window, "EndDrillButton") is { IsOffscreen: false, IsEnabled: true } button
        ? button.AsButton() : null, "the End drill button");
    end.Invoke();
    WaitFor(() => drill.IsEnabled ? drill : null, "the drills to be available again after End drill");
}

void RunsStudySession(Window window)
{
    Select(window, "StudyPage");
    Find(window, "OpenTimer").AsButton().Invoke();
    Button start = WaitFor(() => Find(window, "StartButton") is { IsOffscreen: false, IsEnabled: true } button
        ? button.AsButton() : null, "the Start button");
    start.Invoke();

    Button end = WaitFor(() => Find(window, "EndButton") is { IsOffscreen: false, IsEnabled: true } button
        ? button.AsButton() : null, "Save & end");
    Thread.Sleep(2_000);
    end.Invoke();
    WaitFor(() => Find(window, "StartButton") is { IsOffscreen: false } button ? button : null,
        "the timer to return to Start");
    WaitFor(() => Find(window, "StatusNote").Name.Contains("not saved", StringComparison.Ordinal) ? window : null,
        "the note that a session under one minute is not saved");
}

void BacksUpFromSettings(Window window)
{
    Select(window, "StudyPage");
    // The timer may still be open from the study session check.
    WaitFor(() => window.FindFirstDescendant(match => match.ByName("Study settings")
            .And(match.ByControlType(ControlType.Button))) is { IsOffscreen: false } settings ? settings
        : window.FindFirstDescendant(match => match.ByAutomationId("OpenTimer")) is { IsOffscreen: false } open
            ? Invoked(open) : null, "the Study settings button").AsButton().Invoke();
    // Settings replaces the page tabs; let it finish building before looking inside.
    WaitFor(() => Find(window, "BackButton") is { IsOffscreen: false } back ? back : null, "Settings to open");
    Thread.Sleep(500);
    Select(window, "DailyTab");
    if (Find(window, "StartWithWindows").IsEnabled)
        throw new InvalidOperationException("Start with Windows must stay off for an isolated test home.");
    Find(window, "BackUpNowButton").AsButton().Invoke();
    string folder = Path.Combine(home, "test-eras", "backups", "daily");
    WaitFor(() => Directory.Exists(folder) && Directory.EnumerateFiles(folder, "city-*.db").Any() ? folder : null,
        "a daily backup of the test save");
    WaitFor(() => Find(window, "BackupStatus").Name.Contains("Backed up", StringComparison.Ordinal) ? window : null,
        "the note that the backup finished");
    Find(window, "BackButton").AsButton().Invoke();
}

void CheckSavedSession()
{
    string database = Path.Combine(home, "test-eras", "city.db");
    using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
    {
        DataSource = database, Mode = SqliteOpenMode.ReadOnly, Pooling = false
    }.ToString());
    connection.Open();
    using SqliteCommand command = connection.CreateCommand();
    // StudySource.Timer is 0. Sessions under one minute must never reach the history.
    command.CommandText = "SELECT COUNT(*) FROM study_session WHERE source = 0 AND elapsed_ms < 60000";
    long sessions = Convert.ToInt64(command.ExecuteScalar());
    if (sessions != 0)
        throw new InvalidDataException($"{sessions} timer sessions under one minute reached the test save.");
    Console.WriteLine("PASS the short session stayed out of the save");
}

// Opens the timer and keeps looking for the settings button.
static AutomationElement? Invoked(AutomationElement button)
{
    button.AsButton().Invoke();
    return null;
}

static AutomationElement Find(AutomationElement root, string automationId) =>
    WaitFor(() => root.FindFirstDescendant(match => match.ByAutomationId(automationId)), automationId);

static void Select(AutomationElement root, string automationId)
{
    AutomationElement tab = Find(root, automationId);
    tab.Patterns.SelectionItem.Pattern.Select();
    WaitFor(() => tab.Patterns.SelectionItem.Pattern.IsSelected.Value ? tab : null, $"{automationId} to be selected");
}

static T WaitFor<T>(Func<T?> probe, string what, int seconds = 30) where T : class
{
    var clock = Stopwatch.StartNew();
    Exception? last = null;
    while (clock.Elapsed < TimeSpan.FromSeconds(seconds))
    {
        try
        {
            if (probe() is { } found)
                return found;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The window may still be building its tree; try again.
            last = exception;
        }
        Thread.Sleep(250);
    }
    throw new TimeoutException($"Timed out after {seconds} s waiting for {what}.", last);
}
