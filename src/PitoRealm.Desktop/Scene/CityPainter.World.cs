using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed record StreetSelection(int Plot, int Lots, bool? Fits = null, BuildingView? Preview = null);

internal sealed partial class CityPainter
{
    private const int WorldGround = 30;
    private const int WorldArtFloor = 36;
    private const int WorldStatusTop = 34;
    private static readonly string[] Flame = ["..#..", "..##.", ".###.", "#####", ".###."];
    private readonly WorldCombatMotion combatMotion = new();
    private readonly PixelCanvas worldArt = new(80, Height);
    private readonly PixelCanvas unlitWorldArt = new(80, Height);
    private PixelCanvas? placementArt;
    private bool worldHasMotion;
    private TimeSpan worldFrameAt;

    internal const int PlotPickingHeight = WorldGround + 4;

    private static WorldStreet Street(int width, WorldView world) =>
        new(10, Math.Max(1, Math.Min(26, (width - 20) / Math.Max(8, world.OwnedPlots + 1))));

    private static int SelectablePlotCount(WorldView world) => Math.Min(world.OwnedPlots + 1, world.PlotLimit);

    internal static int? PlotAt(int logicalWidth, WorldView world, double logicalX)
    {
        WorldStreet street = Street(logicalWidth, world);
        if (logicalX < street.Left || logicalX >= street.Left + street.Pitch * SelectablePlotCount(world))
            return null;
        return (int)((logicalX - street.Left) / street.Pitch);
    }

    internal static (int Left, int Right) PlotBounds(int logicalWidth, WorldView world, int plot, int lots = 1)
    {
        WorldStreet street = Street(logicalWidth, world);
        int left = street.Left + plot * street.Pitch;
        return (left, left + lots * street.Pitch);
    }

    internal void PaintStreetInteraction(CitySnapshot city, int? hovered, StreetSelection? selection)
    {
        if (city.World is not { } world)
            return;
        if (selection is not null)
        {
            for (int plot = 0; plot < SelectablePlotCount(world); plot++)
            {
                var (left, right) = PlotBounds(canvas.Width, world, plot);
                uint edge = plot == world.OwnedPlots ? 0xFFD9AC76 : 0xFF758F8C;
                canvas.Fill(left + 1, PlotPickingHeight - 1, Math.Max(1, right - left - 2), 1, edge);
            }
            var (x, end) = PlotBounds(canvas.Width, world, selection.Plot, selection.Lots);
            uint color = selection.Fits switch { true => 0xFF85D5AC, false => 0xFFF09688, _ => 0xFFFFD390 };
            if (selection is { Fits: true, Preview: { } preview })
                PaintPlotPreview(preview, x, end, city.Districts[0].HasPower);
            PlotOutline(x, end, color);
        }

        if (hovered is not int plotHover ||
            selection is not null && plotHover >= selection.Plot && plotHover < selection.Plot + selection.Lots)
            return;
        BuildingView? building = city.Districts[0].Buildings.FirstOrDefault(item =>
            item.Lot is int start && plotHover >= start && plotHover < start + item.Lots);
        var (leftHover, endHover) = PlotBounds(canvas.Width, world, building?.Lot ?? plotHover, building?.Lots ?? 1);
        const uint hoverMark = 0xFFE5EABA;
        PlotOutline(leftHover, endHover, hoverMark);
        if (building is null && endHover - leftHover >= 7)
        {
            int center = (leftHover + endHover) / 2;
            canvas.Fill(center - 2, WorldGround - 6, 5, 1, hoverMark);
            canvas.Fill(center, WorldGround - 8, 1, 5, hoverMark);
        }
    }

    internal void PaintStreetHud(CitySnapshot city, StreetHud? hud = null,
        StreetControl? hover = null, StreetControl? pressed = null, bool open = false) =>
        (hud ?? new StreetHud(canvas.Width, city.Wallet)).Paint(canvas, city, hover, pressed, open);

    private void PlotOutline(int left, int right, uint color)
    {
        uint tint = Rgba.Fade(color, 0.12);
        canvas.Transform(left, 1, right - left, PlotPickingHeight - 2, pixel => Rgba.Over(tint, pixel));
        canvas.Fill(left, 1, 1, PlotPickingHeight - 1, color);
        canvas.Fill(right - 1, 1, 1, PlotPickingHeight - 1, color);
        canvas.Fill(left, 1, right - left, 1, color);
        canvas.Fill(left, PlotPickingHeight - 1, right - left, 1, color);
    }

    private void PaintPlotPreview(BuildingView preview, int left, int right, bool powered)
    {
        if (placementArt?.Width != canvas.Width)
            placementArt = new PixelCanvas(canvas.Width, Height);
        placementArt.Clear();
        PaintWorldBuilding(placementArt, preview, left, Math.Max(1, right - left - 1), WorldGround, powered);
        for (int y = 1; y < WorldGround; y++)
            for (int x = left; x < right; x++)
                canvas.Set(x, y, Rgba.Over(Rgba.Fade(placementArt.Get(x, y), 0.70), canvas.Get(x, y)));
    }

    private static bool SameWorldScenery(CitySnapshot? previous, CitySnapshot current, WorldView world)
    {
        if (previous?.World is not { } old || old.Era != world.Era ||
            old.OwnedPlots != world.OwnedPlots || old.PlotLimit != world.PlotLimit)
            return false;
        DistrictView before = previous.Districts[0], after = current.Districts[0];
        return before.HasPower == after.HasPower &&
            (ReferenceEquals(before.Buildings, after.Buildings) || before.Buildings.SequenceEqual(after.Buildings));
    }

    private void PaintWorld(CitySnapshot city, WorldView world)
    {
        WorldStreet street = Street(canvas.Width, world);
        PaintWorldLandscape(canvas, world.Era, WorldGround);
        Road(canvas, 0, canvas.Width - 1, WorldGround);
        for (int lot = 0; lot < world.OwnedPlots; lot++)
        {
            int x = street.Left + lot * street.Pitch;
            canvas.Fill(x, WorldGround - 1, street.Pitch - 1, 1, 0xFF9A8D70);
            canvas.Set(x, WorldGround - 2, 0xFFAA9D81);
        }
        if (world.OwnedPlots < world.PlotLimit)
        {
            int next = street.Left + world.OwnedPlots * street.Pitch;
            canvas.Fill(next + 1, WorldGround - 2, Math.Max(1, street.Pitch - 3), 2, 0xFF638375);
            canvas.Fill(next + Math.Max(1, street.Pitch / 2), WorldGround - 6, 1, 4, 0xFFD9AD6B);
        }

        DistrictView district = city.Districts[0];
        movingSites.Clear();
        lastSiteFrame = -2;
        ResetBuildingGlow();
        foreach (BuildingView building in district.Buildings)
        {
            if (building.Lot is not { } lot)
                continue;
            int left = street.Left + lot * street.Pitch;
            int available = Math.Max(1, street.Pitch * building.Lots - 1);
            if (building.Operational && building.Condition == Condition.Intact &&
                WorldRules.Profile(building.CatalogId) is { } site)
                movingSites.Add(new(building, site, left, available));
            else
                PaintWorldBuilding(canvas, building, left, available, WorldGround, building.Operational);
        }
        NoteBuildings(district, street, worldFrameAt);
        CompositeBuildingGlow();
    }

    // The bar names a number only when it needs attention: a calm city shows the street, coins and buttons alone.
    internal const long StatusWarningMilliseconds = 24 * 3_600_000L;

    private void PaintWorldStatus(DistrictView district, WorldView world)
    {
        bool alert = world.Event is not null;
        canvas.Fill(0, WorldStatusTop, canvas.Width, Height - WorldStatusTop, StatusBackground);
        canvas.Fill(0, WorldStatusTop, canvas.Width, 1, alert ? WarningInk : StatusBorder);
        int x = 7;
        int draw = world.PowerGrid?.DrawPerHour ?? world.FuelReserve?.DrawPerHour ?? 0;
        if (!district.HasPower || draw > 0 && district.ReserveMilliseconds < StatusWarningMilliseconds)
        {
            Shape(canvas, x, 35, world.FuelReserve is not null ? Flame : Bolt, district.HasPower ? PowerInk : WarningInk);
            x += 8 + canvas.Text(x + 8, 35, district.HasPower ? PowerRemaining(district.ReserveMilliseconds) : "OFF", WarningInk) + 6;
        }
        if (world.Population > 0 && world.Food.HoursLeft is { } hours && hours * 3_600_000m < StatusWarningMilliseconds)
            x += canvas.Text(x, 35, $"FOOD {PowerRemaining((long)(hours * 3_600_000m))}", WarningInk) + 6;
        if (world.Event is { } episode)
        {
            DateTimeOffset deadline = episode.Stage == WorldEventStage.Warning ? episode.StartsAt : episode.RetreatAt;
            long remaining = Math.Max(0, (long)(deadline - episode.ObservedAt).TotalMilliseconds);
            string time = remaining < 60_000 ? Clock(remaining) : PowerRemaining(remaining);
            x += canvas.Text(x, 35, $"! {time}", WarningInk) + 6;
            // Defense only matters while an incident is near.
            x += canvas.Text(x, 35, $"PD {district.PolicePoints}", PoliceInk) + 5;
            canvas.Text(x, 35, $"MIL {district.ArmyPoints}", ArmyInk);
        }
    }

    internal void PaintWorldBuilding(PixelCanvas target, BuildingView building, int x, int available, int ground, bool power)
    {
        (int sourceWidth, int sourceHeight) = PrepareBuildingArt(worldArt, building, power);
        bool collectLights = ReferenceEquals(target, canvas) && power && building.Condition != Condition.Ruined;
        if (collectLights)
            PrepareBuildingArt(unlitWorldArt, building, power: false);

        int sourceTop = WorldArtFloor - sourceHeight + 1;
        // Land width is a layout constraint. Both sprite axes always use the same scale.
        double scale = Math.Min(1, Math.Min(available / (double)sourceWidth, (WorldGround - 1) / (double)sourceHeight));
        int width = Math.Max(1, (int)Math.Round(sourceWidth * scale));
        int height = Math.Max(1, (int)Math.Round(sourceHeight * scale));
        int left = x + (available - width) / 2;
        for (int dy = 0; dy < height; dy++)
        {
            int sourceY = sourceTop + (2 * dy + 1) * sourceHeight / (2 * height);
            int py = ground - height + dy;
            for (int dx = 0; dx < width; dx++)
            {
                int sourceX = (2 * dx + 1) * sourceWidth / (2 * width);
                uint pixel = worldArt.Get(sourceX, sourceY);
                if (pixel == 0)
                    continue;
                int px = left + dx;
                target.Set(px, py, pixel);
                if (collectLights && EmitsLight(pixel, unlitWorldArt.Get(sourceX, sourceY)))
                    StoreBuildingGlow(px, py, pixel);
            }
        }
    }

    private static (int Width, int Height) PrepareBuildingArt(PixelCanvas art, BuildingView building, bool power)
    {
        art.Clear();
        int sourceWidth, sourceHeight;
        uint wall;
        WorldCatalogItem? profile = WorldRules.Profile(building.CatalogId);
        if (profile is not null)
        {
            EraSprite sprite = EraSprites[building.CatalogId];
            sprite.Paint(art, profile.Era, power);
            sourceWidth = sprite.Width;
            sourceHeight = sprite.Height;
            wall = EraMaterials[(int)profile.Era].Wall;
        }
        else
        {
            CatalogItem? item = Text.Item(building.CatalogId);
            sourceWidth = item is { Lots: > 0 } ? item.Lots * LotWidth - 1 : FacilityArtWidth(building.CatalogId);
            sourceHeight = WorldArtFloor - DrawIntact(art, building.CatalogId, 0, WorldArtFloor, power, false) + 1;
            wall = Look(building.CatalogId).Wall;
        }

        int sourceTop = WorldArtFloor - sourceHeight + 1;
        DrawStructuralTexture(art, sourceWidth, sourceTop, WorldArtFloor, building.Condition, Hash(building.Id), wall);
        if (building.Condition != Condition.Ruined && (profile is null || building.Condition != Condition.Intact))
            DrawFacadeLight(art, sourceWidth, sourceTop, WorldArtFloor, power);
        return (sourceWidth, sourceHeight);
    }

    private void PaintWorldActors(CitySnapshot city, WorldView world, TimeSpan elapsed)
    {
        WorldStreet street = Street(canvas.Width, world);
        ArrangeGarage(world, street, elapsed);
        if (world.Event != null || elapsed == TimeSpan.Zero || world.Residents.Count == 0)
            neighbours = null;
        if (world.Event is { } alert)
            PaintThreatSignal(alert, elapsed);
        if (world.Event is { Stage: WorldEventStage.Active } incident)
        {
            double fraction = combatMotion.Progress(elapsed);
            foreach (WorldUnitView unit in incident.Units)
            {
                if (unit.Action == WorldUnitAction.Sheltered)
                    continue;
                int position = combatMotion.Position(unit, fraction);
                int x = street.At(position);
                DrawWorldUnit(unit, x, elapsed, fraction);
                if (unit.Health > 0 && unit.TargetPosition is { } target)
                {
                    double spark = elapsed == TimeSpan.Zero ? 0.3 : incident.Drill ? fraction
                        : (elapsed.TotalSeconds + unit.Id * 0.17) % 2.4 / 2.4;
                    if (spark < 0.65)
                    {
                        int targetX = street.At(target);
                        if (unit.Kind is WorldUnitKind.Rioter or WorldUnitKind.Wildlife or WorldUnitKind.Mammoth
                            or WorldUnitKind.Raider or WorldUnitKind.SiegeRam or WorldUnitKind.SteamEngine
                            or WorldUnitKind.Scout or WorldUnitKind.Sentinel)
                            PaintImpact(targetX, WorldGround - 5, 0xFFFFAE67);
                        else
                            DrawSpark(x, targetX, unit.Kind switch
                                {
                                    WorldUnitKind.Helicopter => 10,
                                    WorldUnitKind.Drone or WorldUnitKind.Alien => WorldGround - 14,
                                    _ => WorldGround - 4
                                },
                                unit.Kind == WorldUnitKind.Alien ? 0xFFD483FF : unit.Hostile ? 0xFFFF756C : 0xFFFFD664, spark);
                    }
                }
            }
            return;
        }

        int distance = Math.Max(1, street.Pitch * world.OwnedPlots - 6);
        if (elapsed > TimeSpan.Zero && world.Event is null && world.Residents.Count != 0)
            PaintNeighbours(world, street, elapsed);
        else
        {
            DateTimeOffset at = world.ObservedAt + (elapsed == TimeSpan.Zero ? TimeSpan.Zero : elapsed - worldFrameAt);
            foreach (WorldResidentView resident in world.Residents)
            {
                ResidentPose pose = resident.PoseAt(at);
                DrawResident(street.At(pose.Position) - 2, WorldGround - 7, resident.Id, pose.FacingRight,
                    (int)(elapsed.TotalMilliseconds / (pose.Activity == ResidentActivity.Running ? 84 : 170) + resident.Id) % 4,
                    resident.KindId, pose.Activity);
            }
        }
        PaintGarage();
        if (world.Era >= Era.Industrial)
        {
            int roadEnd = Math.Max(WorldRules.UnitsPerPlot, world.OwnedPlots * WorldRules.UnitsPerPlot) - 1;
            int slots = personal.Count == 0 ? WorldRules.RoadVehicles : Math.Clamp(garageWidth / 20, 0, 4) - personal.Count;
            for (int i = 0; i < slots; i++)
                DrawCar(street.At((i + 1) * roadEnd / (WorldRules.RoadVehicles + 1)), WorldGround - 2,
                    wrecked: i < world.DamagedVehicles);
            DistrictView district = city.Districts[0];
            if (district.PolicePoints > 0)
            {
                var (x, right) = Cruise(26, 83);
                PaintVehicle(PoliceCar, x, WorldGround - 4, right, inSky: false, alternate: false);
            }
            if (district.Buildings.Any(building => building.Condition == Condition.Intact &&
                building.CatalogId is "modern_command" or "guard_barracks"))
            {
                var (x, right) = Cruise(18, 139);
                PaintVehicle(Helicopter, x, 3, right, inSky: true, (int)(elapsed.TotalMilliseconds / 160) % 2 == 0,
                    translucentSky: true);
            }
        }

        (int X, bool Right) Cruise(int speed, int phase)
        {
            int range = Math.Max(1, distance - 15);
            int step = (int)((elapsed.TotalSeconds * speed + phase) % (range * 2));
            return (street.Left + (step < range ? step : range * 2 - step), step < range);
        }
    }

    private void DrawWorldUnit(WorldUnitView unit, int x, TimeSpan elapsed, double movement)
    {
        int y = WorldGround - 7;
        if (unit.Kind == WorldUnitKind.Vehicle)
        {
            DrawCar(x, WorldGround - 2, unit.Health == 0);
            return;
        }
        if (unit.Health <= 0)
        {
            canvas.Fill(x - 2, WorldGround - 1, 5, 2, 0xFF73676B);
            return;
        }
        bool alternate = (int)(elapsed.TotalMilliseconds / 130) % 2 == 0;
        if (unit.Kind == WorldUnitKind.PoliceCar)
        {
            PaintVehicle(PoliceCar, x - 6, WorldGround - 5, unit.FacingRight, inSky: false, alternate);
            return;
        }
        if (unit.Kind == WorldUnitKind.Helicopter)
        {
            PaintVehicle(Helicopter, x - 7, 3, unit.FacingRight, inSky: true, alternate, occlude: false);
            return;
        }
        if (unit.Kind is WorldUnitKind.Civilian or WorldUnitKind.Rioter)
        {
            bool right = unit.FacingRight;
            if (unit.Kind == WorldUnitKind.Rioter)
                Halo(x, y + 1, RiotSignal, 5, 54);
            ResidentActivity activity = unit.Action == WorldUnitAction.Fleeing ? ResidentActivity.Running
                : unit.Action == WorldUnitAction.Moving ? ResidentActivity.Walking : ResidentActivity.Resting;
            DrawResident(x - 2, y, unit.ResidentId ?? unit.Id, right, (int)(elapsed.TotalMilliseconds / 110 + unit.Id) % 4,
                unit.ResidentKindId, activity);
            if (unit.Kind == WorldUnitKind.Rioter)
            {
                // Their face and clothing stay the same when a resident joins the crowd.
                canvas.Set(x, y - 3, 0xFFFFB253);
                if (unit.Action is WorldUnitAction.Protesting or WorldUnitAction.Attacking)
                    canvas.Set(x + (right ? 3 : -3), y + 1, 0xFFFFB253);
            }
            return;
        }
        if (unit.Hostile)
        {
            DrawHostile(unit, x, y, elapsed);
            return;
        }
        const uint paint = 0xFF8CDECC;
        if (unit.Kind is WorldUnitKind.Wildlife or WorldUnitKind.Mammoth)
        {
            int length = unit.Kind == WorldUnitKind.Mammoth ? 9 : 6;
            canvas.Fill(x - 4, y + 1, length, 4, paint);
            canvas.Fill(x + length - 5, y + 3, 2, 4, paint);
            canvas.Set(x + length - 2, y + 5, 0xFFF6E8C4);
            canvas.Fill(x - 3, y + 5, 1, 2, 0xFF282736);
            canvas.Fill(x, y + 5, 1, 2, 0xFF282736);
            return;
        }
        if (unit.Kind == WorldUnitKind.Drone)
        {
            canvas.Fill(x - 6, y - 10, 13, 1, paint);
            canvas.Fill(x - 3, y - 9, 7, 3, 0xFF406575);
            canvas.Fill(x - 1, y - 8, 3, 1, paint);
            return;
        }
        uint uniform = unit.Kind switch
        {
            WorldUnitKind.Patrol => 0xFF568FF0,
            WorldUnitKind.Gunner => 0xFF8DA77D,
            WorldUnitKind.Sentinel => 0xFFDDA36B,
            _ => 0xFF9ACAB0
        };
        bool moving = unit.Action is WorldUnitAction.Moving or WorldUnitAction.Deploying && movement < 1;
        if (unit.Kind == WorldUnitKind.Patrol && unit.Action == WorldUnitAction.Deploying && movement < 0.2)
            return;
        DrawResident(x - 2, y, unit.Id, unit.FacingRight, (int)(elapsed.TotalMilliseconds / 120 + unit.Id) % 4,
            activity: moving ? ResidentActivity.Running : ResidentActivity.Resting, uniform: uniform);
        if (unit.Kind is WorldUnitKind.Patrol or WorldUnitKind.Gunner or WorldUnitKind.Guard)
            canvas.Fill(x - 2, y, 5, 1, uniform);
        if (unit.Action == WorldUnitAction.Attacking)
            canvas.Fill(x + (unit.FacingRight ? 2 : -4), y + 3, 3, 1, 0xFFC9C7BC);
    }

    private void DrawCar(int x, int y, bool wrecked)
    {
        canvas.Fill(x - 3, y - 1, 7, 1, wrecked ? 0xFF5B5050 : 0xFF91B0BA);
        canvas.Fill(x - 5, y, 11, 2, wrecked ? 0xFF82675D : 0xFFD0D8CC);
        canvas.Set(x - 3, y + 2, 0xFF282736);
        canvas.Set(x + 3, y + 2, 0xFF282736);
        if (wrecked)
            canvas.Set(x + 1, y - 2, 0xFFB38167);
    }

    private void DrawSpark(int start, int target, int y, uint color, double fraction)
    {
        int length = target - start;
        int position = start + (int)Math.Round(length * Math.Min(1, fraction * 2));
        int height = y + (int)Math.Round((WorldGround - 4 - y) * Math.Min(1, fraction * 2));
        canvas.Fill(position - 1, height, 3, 1, color);
        if (Math.Abs(target - position) < 6)
            canvas.Set(target, height - 1, color);
    }

    private readonly record struct WorldStreet(int Left, int Pitch)
    {
        public int At(int position) => Left + position * Pitch / WorldRules.UnitsPerPlot;
    }
}
