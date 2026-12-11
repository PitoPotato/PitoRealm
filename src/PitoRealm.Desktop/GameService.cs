using PitoRealm.Core;
using PitoRealm.Desktop.Panel;

namespace PitoRealm.Desktop;

/// <summary>
/// Owns the engine for the life of the app. Reads a snapshot every second, which also advances the
/// simulation (the same work as <see cref="PitoRealmEngine.RunBackgroundAsync"/>), and runs commands off
/// the UI thread.
/// </summary>
internal sealed class GameService : IDisposable
{
    private readonly PitoRealmEngine engine;
    private readonly FocusGuard focusGuard;
    private readonly CancellationTokenSource stop = new();
    private readonly object gate = new();
    private readonly object commandGate = new();
    private Task? loop;
    private CitySnapshot? latest;

    public GameService(EngineOptions options)
    {
        UsesUnified = options.Unified;
        HasTestControls = options.EnableDrillControls;
        focusGuard = new FocusGuard(options.DatabasePath);
        engine = new PitoRealmEngine(options, focusActivity: focusGuard.IsBlocked);
    }

    public bool UsesUnified { get; }
    public bool HasTestControls { get; }
    public FocusGuardSettings FocusSettings => focusGuard.Settings;

    /// <summary>Raised on a background thread with each newer snapshot. Handlers must return quickly.</summary>
    public event Action<CitySnapshot>? Updated;

    /// <summary>Raised on a background thread if the update loop stops on an error.</summary>
    public event Action<Exception>? Failed;

    public CitySnapshot? Latest
    {
        get
        {
            lock (gate)
                return latest;
        }
    }

    public void Start() => loop ??= Task.Run(RunAsync);

    private async Task RunAsync()
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            do
            {
                Publish(engine.GetSnapshot());
            }
            while (await timer.WaitForNextTickAsync(stop.Token).ConfigureAwait(false));
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException) when (stop.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Failed?.Invoke(exception);
        }
    }

    /// <summary>Use <paramref name="interaction"/> when the player opens the panel: it may publish a due warning.</summary>
    public Task<CitySnapshot> RefreshAsync(bool interaction) =>
        Task.Run(() => Publish(engine.GetSnapshot(interaction)));

    public Task<CommandResult> ExecuteAsync(GameCommand command) => Task.Run(() =>
    {
        lock (commandGate)
        {
            CommandResult result = engine.Execute(command, Guid.NewGuid().ToString("N"));
            Publish(engine.GetSnapshot());
            return result;
        }
    });

    public Task<CommandResult> StartStudyAsync(int? minutes, FocusGuardSettings settings, string? subjectId, string? taskId) => Task.Run(() =>
    {
        lock (commandGate)
        {
            if (engine.GetSnapshot().ActiveFocus is not null)
                return new CommandResult(false, "focus_already_running");
            FocusGuardSettings previous = focusGuard.Settings;
            focusGuard.Apply(settings);
            CommandResult result = engine.Execute(new StartStudySession(minutes, settings.Enabled)
            {
                StudySubjectId = subjectId,
                StudyTaskId = taskId
            });
            if (result.Success)
                focusGuard.Save(settings);
            else
                focusGuard.Apply(previous);
            Publish(engine.GetSnapshot());
            return result;
        }
    });

    public Task<IReadOnlyList<HistoryEntry>> HistoryAsync(long? beforeSequence, int limit) =>
        Task.Run(() => engine.GetHistory(beforeSequence, limit));

    public Task<StudyDashboard> StudyDashboardAsync(int historyLimit) =>
        Task.Run(() => engine.GetStudyDashboard(historyLimit));

    private CitySnapshot Publish(CitySnapshot snapshot)
    {
        lock (gate)
        {
            // Commands and the timer read snapshots on different threads; drop one that arrives late.
            if (latest is not null && (snapshot.Now < latest.Now ||
                                       snapshot.HistoryVersion < latest.HistoryVersion ||
                                       snapshot.StudyRevision < latest.StudyRevision))
                return snapshot;
            latest = snapshot;
            Updated?.Invoke(snapshot);
        }
        return snapshot;
    }

    public void Dispose()
    {
        stop.Cancel();
        try
        {
            loop?.Wait(TimeSpan.FromSeconds(5));
        }
        catch (AggregateException)
        {
        }
        engine.Dispose();
        stop.Dispose();
    }
}
