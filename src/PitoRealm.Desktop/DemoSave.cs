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
            ? [(30, 600), (60, 270), (180, 35)]
            : [(30, 36), (60, 5), (180, 2)];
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
        string? fuel = null;
        foreach (EraRule era in WorldRules.Eras.Take((int)end + 1))
        {
            if (era.Era < Era.Industrial)
            {
                string source = WorldRules.Catalog.Single(p => p.Era == era.Era && p.FuelProductionPerHour > 0).Building.Id;
                if (fuel == null) fuel = Build(source);
                else Execute(city, new UpgradeBuilding(fuel, source));
            }
            foreach (var goal in era.Requirements)
                for (int count = 0; count < goal.Count; count++)
                    Build(goal.CatalogId);
            if (era.Era == Era.Primitive)
            {
                Build("camp_cave");
                Build("camp_forage");
                Build("camp_basket");
            }
            if (era.Era == Era.Bronze) Build("bronze_hall");
            if (era.Era == Era.Medieval) Build("medieval_hall");
            if (era.Era == Era.Industrial) Build("industrial_plant");
            if (era.Era == end) break;
            EraGoal target = CityGoals.Targets[(int)era.Era];
            while (nextPlot < target.Plots) Execute(city, new BuyLand(nextPlot++));
            Execute(city, new RecruitResidents(target.Population - city.GetSnapshot().World!.Population));
            Execute(city, new AdvanceEra());
        }
        if (developed)
        {
            Build("modern_police");
            Build("modern_greenhouse");
            Build("modern_cold_store");
            Execute(city, new BuySupplies(1, 3));
        }
        Execute(city, new BuyLand(nextPlot));
        var world = city.GetSnapshot().World!;
        Execute(city, new RecruitResidents(world.FreeResidentSlots));
        Execute(city, new BuyUtilityPack(1));
        Execute(city, new BuyUtilityPack(1));
        foreach (var model in GarageRules.Models.Where(m => m.Era <= end))
            Execute(city, new PurchaseVehicle(model.Id));
        Execute(city, new SetVehicleDisplay(GarageRules.Models.Where(m => m.Era <= end).Reverse().Take(4).Select(m => m.Id).ToArray()));

        string Build(string catalogId)
        {
            int start = nextPlot;
            int lots = WorldRules.Profile(catalogId)!.Building.Lots;
            for (int offset = 0; offset < lots; offset++)
                Execute(city, new BuyLand(nextPlot++));
            return Execute(city, new PurchaseBuilding(catalogId, 1, start)).EntityId!;
        }
    }

    private static CommandResult Execute(PitoRealmEngine city, GameCommand command)
    {
        CommandResult result = city.Execute(command);
        if (!result.Success)
            throw new InvalidDataException($"Could not create the demo city ({command}: {result.Code}).");
        return result;
    }

    private sealed class SetupClock(DateTimeOffset start) : IGameClock
    {
        public TimeSpan AwakeTime { get; private set; }
        public DateTimeOffset UtcNow => start + AwakeTime;

        public void Advance(TimeSpan duration) => AwakeTime += duration;
    }
}
