using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed class WorldCombatMotion
{
    private readonly Dictionary<int, Movement> units = [];
    private (string Rule, DateTimeOffset StartsAt)? incident;
    private int tick;
    private TimeSpan started;
    private TimeSpan duration;

    public void Observe(WorldEventView? episode, TimeSpan elapsed)
    {
        if (episode is not { Stage: WorldEventStage.Active })
        {
            incident = null;
            units.Clear();
            return;
        }

        var identity = (episode.Id, episode.StartsAt);
        bool continuing = incident == identity && episode.Tick >= tick;
        if (continuing && episode.Tick == tick)
            return;

        double progress = Progress(elapsed);
        if (!continuing)
            units.Clear();
        foreach (WorldUnitView unit in episode.Units)
        {
            // Start at the displayed position if this step arrived before the previous one finished.
            double from = units.TryGetValue(unit.Id, out Movement previous)
                ? previous.At(progress) : unit.PreviousPosition;
            units[unit.Id] = new(from, unit.Position);
        }
        incident = identity;
        tick = episode.Tick;
        started = elapsed;
        duration = episode.Drill ? episode.Timing.Step * 0.85 : TimeSpan.FromSeconds(3);
    }

    public double Progress(TimeSpan elapsed) => elapsed == TimeSpan.Zero || duration <= TimeSpan.Zero
        ? 1 : Math.Clamp((elapsed - started) / duration, 0, 1);

    public int Position(WorldUnitView unit, double progress) => units.TryGetValue(unit.Id, out Movement movement)
        ? (int)Math.Round(movement.At(progress)) : unit.Position;

    private readonly record struct Movement(double From, int To)
    {
        public double At(double progress) => From + (To - From) * progress;
    }
}
