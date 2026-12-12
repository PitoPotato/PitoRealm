using PitoRealm.Core;

namespace PitoRealm.Desktop;

internal enum CityProfile { Live, SmallDemo, LargeDemo, Test }

internal static class DemoSave
{
    public static EngineOptions Options(CityProfile profile)
    {
        string liveDirectory = Path.GetDirectoryName(EngineOptions.ForLocalUser().DatabasePath)!;
        string folder = profile switch
        {
            CityProfile.Test => "test-eras",
            CityProfile.LargeDemo => "demo-large-eras",
            _ => "demo-eras"
        };
        return new(Path.Combine(liveDirectory, folder, "city.db"), Seed: $"pito-{folder}",
            Unified: true, EnableDrills: true, EnableDrillControls: profile == CityProfile.Test);
    }

    public static void EnsureCreated(EngineOptions options, CityProfile profile)
    {
        if (File.Exists(options.DatabasePath))
            return;

        string directory = Path.GetDirectoryName(options.DatabasePath)!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, $"seed-{Guid.NewGuid():N}.db");
        try
        {
            Populate(options with { DatabasePath = temporary }, profile);
            // The engine has closed its only connection and checkpointed SQLite before publication.
            if (File.Exists(temporary + "-wal") && new FileInfo(temporary + "-wal").Length > 0)
                throw new InvalidDataException("The demo save was not written.");
            File.Move(temporary, options.DatabasePath);
        }
        finally
        {
            foreach (string suffix in new[] { "", "-wal", "-shm", ".lock" })
                File.Delete(temporary + suffix);
        }
    }

    private static void Populate(EngineOptions options, CityProfile profile)
    {
        // Earn through the ordinary engine. The clock is virtual only inside this new demo save.
        bool developed = profile is CityProfile.LargeDemo or CityProfile.Test;
        (int Minutes, int Count)[] sessions = developed
            ? [(30, 350), (60, 90), (180, 18)]
            : [(30, 24), (60, 5), (180, 2)];
        int total = sessions.Sum(group => group.Minutes * group.Count);
        var clock = new SetupClock(DateTimeOffset.UtcNow.AddMinutes(-total));
        using var city = new PitoRealmEngine(options, clock);
        foreach (var group in sessions)
        {
            for (int index = 0; index < group.Count; index++)
            {
                Execute(city, new StartFocus(group.Minutes));
                clock.Advance(TimeSpan.FromMinutes(group.Minutes));
                if (city.GetSnapshot().ActiveFocus is not null)
                    throw new InvalidDataException("The demo study session did not complete.");
            }
        }

        int nextPlot = 0;
        Era end = developed ? Era.Modern : Era.Primitive;
        foreach (EraRule era in WorldRules.Eras.Take((int)end + 1))
        {
            foreach (EraRequirement goal in era.Requirements)
            {
                for (int count = 0; count < goal.Count; count++)
                    Build(goal.CatalogId);
            }
            if (era.Era != end)
                Execute(city, new AdvanceEra());
        }
        if (end == Era.Modern)
        {
            Build("modern_police");
            Execute(city, new BuyUtilityPack(1));
            Execute(city, new BuyUtilityPack(1));
            Execute(city, new BuySupplies(1, 3));
        }
        else
            Build("camp_woodpile");
        Execute(city, new BuyLand(nextPlot));
        Execute(city, new RecruitResidents(city.GetSnapshot().World!.ResidentCapacity));

        void Build(string catalogId)
        {
            int start = nextPlot;
            int lots = WorldRules.Profile(catalogId)!.Building.Lots;
            for (int offset = 0; offset < lots; offset++)
                Execute(city, new BuyLand(nextPlot++));
            Execute(city, new PurchaseBuilding(catalogId, 1, start));
        }
    }

    private static void Execute(PitoRealmEngine city, GameCommand command)
    {
        CommandResult result = city.Execute(command);
        if (!result.Success)
            throw new InvalidDataException($"Could not create the demo city ({command}: {result.Code}).");
    }

    private sealed class SetupClock(DateTimeOffset start) : IGameClock
    {
        public TimeSpan AwakeTime { get; private set; }
        public DateTimeOffset UtcNow => start + AwakeTime;

        public void Advance(TimeSpan duration) => AwakeTime += duration;
    }
}
