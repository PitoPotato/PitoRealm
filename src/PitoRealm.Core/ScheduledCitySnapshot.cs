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
        if (focus is { GuardPaused: false })
        {
            long advanced = Math.Max(0, (awake - AwakeAt).Ticks / TimeSpan.TicksPerMillisecond);
            if (!focus.IsStopwatch)
                advanced = Math.Min(advanced, focus.RemainingMilliseconds);
            long elapsed = focus.ElapsedMilliseconds + advanced;
            focus = focus with
            {
                ElapsedMilliseconds = elapsed,
                RemainingMilliseconds = focus.IsStopwatch ? 0 : focus.RemainingMilliseconds - advanced,
                RewardCoins = focus.IsStopwatch ? Rules.FocusEarnings(elapsed / 60_000) : focus.RewardCoins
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
                Event = world.Event is { } episode ? episode with { ObservedAt = episode.ObservedAt + since } : null
            };
        }

        return City with { Now = now, ActiveFocus = focus, StudyTimer = study, Districts = districts, World = world };
    }
}
