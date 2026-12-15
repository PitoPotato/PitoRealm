using System.Windows.Threading;

namespace PitoRealm.Desktop.Daily;

/// <summary>
/// Start with Windows, global study hotkeys and daily save backups for one running city. Lives on the UI thread.
/// </summary>
internal sealed class DailyTools : IDisposable
{
    private static readonly TimeSpan BackupCheck = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan FirstBackupDelay = TimeSpan.FromMinutes(1);

    private readonly GameService game;
    private readonly string databasePath;
    private readonly string preferencesPath;
    private readonly Action<StudyHotkey> hotkeyPressed;
    private readonly Action<string> warn;
    private readonly StartupRegistration startup = new();
    private readonly DispatcherTimer backupTimer;
    private StudyHotkeys? hotkeys;
    private bool backingUp;
    private bool warnedBackup;
    private bool disposed;

    /// <param name="canRegisterStartup">Only the player's live city, started from a real executable, can start with Windows.</param>
    /// <param name="warn">Shows a problem the player should know about, such as a failed backup.</param>
    public DailyTools(GameService game, string databasePath, bool canRegisterStartup, Action<StudyHotkey> hotkeyPressed,
        Action<string> warn)
    {
        this.game = game;
        this.databasePath = Path.GetFullPath(databasePath);
        this.hotkeyPressed = hotkeyPressed;
        this.warn = warn;
        preferencesPath = DailyPreferences.PathFor(databasePath);
        Preferences = DailyPreferences.Load(preferencesPath);
        StartupExecutable = canRegisterStartup ? StartupRegistration.CurrentExecutable : null;
        ApplyHotkeys();
        backupTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = FirstBackupDelay };
        backupTimer.Tick += async (_, _) =>
        {
            backupTimer.Interval = BackupCheck;
            await BackUpIfDue();
        };
        backupTimer.Start();
    }

    public DailyPreferences Preferences { get; private set; }

    /// <summary>The executable that Start with Windows would launch, or null when the switch is unavailable.</summary>
    public string? StartupExecutable { get; }

    public StartupState Startup => StartupExecutable is { } executable ? startup.Read(executable) : StartupState.Off;

    public IReadOnlyList<string> UnavailableHotkeys => hotkeys?.Unavailable ?? [];

    public string BackupFolder => SaveBackups.FolderFor(databasePath);

    public IReadOnlyList<(DateOnly Day, string Path)> Backups => SaveBackups.List(databasePath);

    public event Action? Changed;

    public void SetStartup(bool enabled)
    {
        if (StartupExecutable is not { } executable)
            return;
        if (enabled)
            startup.Enable(executable);
        else
            startup.Disable();
        Changed?.Invoke();
    }

    public void SetHotkeys(bool enabled)
    {
        Save(Preferences with { Hotkeys = enabled });
        ApplyHotkeys();
        Changed?.Invoke();
    }

    public async Task SetDailyBackups(bool enabled)
    {
        Save(Preferences with { DailyBackups = enabled });
        Changed?.Invoke();
        if (enabled)
            await BackUpIfDue();
    }

    /// <summary>Writes today's copy now, replacing one made earlier today.</summary>
    public async Task<string> BackUpNow()
    {
        if (backingUp)
            throw new InvalidOperationException("A backup is already running.");
        backingUp = true;
        try
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.Now);
            string path = await Task.Run(() => SaveBackups.Create(databasePath, today,
                temporary => game.BackupAsync(temporary).GetAwaiter().GetResult()));
            warnedBackup = false;
            Changed?.Invoke();
            return path;
        }
        finally
        {
            backingUp = false;
        }
    }

    private async Task BackUpIfDue()
    {
        if (disposed || backingUp || !Preferences.DailyBackups ||
            !SaveBackups.IsDue(databasePath, DateOnly.FromDateTime(DateTime.Now)))
            return;
        try
        {
            await BackUpNow();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
            InvalidOperationException or ObjectDisposedException or Microsoft.Data.Sqlite.SqliteException)
        {
            if (!disposed && !warnedBackup)
            {
                warnedBackup = true;
                warn($"Could not back up the city today: {exception.Message}");
            }
        }
    }

    private void ApplyHotkeys()
    {
        hotkeys?.Dispose();
        hotkeys = Preferences.Hotkeys && !disposed ? new StudyHotkeys(hotkeyPressed) : null;
    }

    private void Save(DailyPreferences next)
    {
        Preferences = next;
        DailyPreferences.Save(preferencesPath, next);
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        backupTimer.Stop();
        hotkeys?.Dispose();
        hotkeys = null;
    }
}
