namespace PitoRealm.Core;

/// <summary>The committed city data plus the clocks needed to display it until the next engine update.</summary>
public readonly record struct ScheduledCitySnapshot(CitySnapshot City, TimeSpan AwakeAt, TimeSpan? WakeAfter)
{
    public CitySnapshot Project(DateTimeOffset utc, TimeSpan awake)
    {
        DateTimeOffset now = utc > City.Now ? utc : City.Now;
        TimeSpan since = now - City.Now;
        FocusView? focus = City.ActiveFocus;
        StudyTimerProgress? study = City.StudyTimer;
        long elapsedSinceSample = Math.Max(0, (awake - AwakeAt).Ticks / TimeSpan.TicksPerMillisecond);
        long breakBank = City.StudyBreakBankMilliseconds;
        if (focus?.StudyBreak is { IsResting: true } rest)
        {
            focus = focus with { StudyBreak = rest with { RemainingMilliseconds = Math.Max(0, rest.RemainingMilliseconds - elapsedSinceSample) } };
            if (rest.Mode == StudyBreakMode.Accumulate)
                breakBank = Math.Max(0, breakBank - elapsedSinceSample);
        }
        else if (focus is { GuardPaused: false } && focus.StudyBreak?.AwaitingResume != true)
        {
            long advanced = elapsedSinceSample;
            if (!focus.IsStopwatch)
                advanced = Math.Min(advanced, focus.RemainingMilliseconds);
            StudyBreakView? nextBreak = focus.StudyBreak;
            if (nextBreak?.UntilNextMilliseconds is { } untilNext)
            {
                if (nextBreak.Mode == StudyBreakMode.Fixed)
                    advanced = Math.Min(advanced, untilNext);
                nextBreak = nextBreak with { UntilNextMilliseconds = Math.Max(0, untilNext - advanced) };
            }
            long elapsed = focus.ElapsedMilliseconds + advanced;
            focus = focus with
            {
                ElapsedMilliseconds = elapsed,
                RemainingMilliseconds = focus.IsStopwatch ? 0 : focus.RemainingMilliseconds - advanced,
                RewardCoins = focus.IsStopwatch ? Rules.FocusEarnings(elapsed / 60_000) : focus.RewardCoins,
                StudyBreak = nextBreak
            };
            if (study is not null)
                study = study with { TodayMilliseconds = study.TodayMilliseconds + advanced };
        }

        IReadOnlyList<DistrictView> districts = City.Districts;
        if (since > TimeSpan.Zero && districts.Any(district => district.ReserveUntil is not null && district.ReserveMilliseconds > 0))
        {
            districts = districts.Select(district =>
            {
                if (district.ReserveUntil is null || district.ReserveMilliseconds == 0)
                    return district;
                long reserve = Math.Max(0, district.ReserveMilliseconds - (long)since.TotalMilliseconds);
                return district with
                {
                    ReserveMilliseconds = reserve,
                    LowReserve = district.Status == DistrictStatus.Active && reserve <= Rules.LowReserve.TotalMilliseconds
                };
            }).ToArray();
        }

        WorldView? world = City.World;
        if (world is not null && since > TimeSpan.Zero)
        {
            world = world with
            {
                ObservedAt = world.ObservedAt + since,
                Food = world.Food.Project(since, awake > AwakeAt ? awake - AwakeAt : TimeSpan.Zero),
                Advancement = world.Advancement is { } goal ? goal with { Stored = ProjectStock(goal.Stored, goal.Draw) } : null,
                Event = world.Event is { } episode ? episode with { ObservedAt = episode.ObservedAt + since } : null,
                PowerGrid = world.PowerGrid is { } grid
                    ? grid with { StoredUnits = ProjectStock(grid.StoredUnits, grid.DrawPerHour) }
                    : null,
                FuelReserve = world.FuelReserve is { } fuel
                    ? fuel with { StoredUnits = ProjectStock(fuel.StoredUnits, fuel.DrawPerHour) }
                    : null
            };
        }

        return City with
        {
            Now = now, ActiveFocus = focus, StudyTimer = study, StudyBreakBankMilliseconds = breakBank,
            Districts = districts, World = world
        };

        decimal ProjectStock(decimal stock, int draw) => Math.Max(0, stock - since.Ticks * (decimal)draw / TimeSpan.TicksPerHour);
    }
}
