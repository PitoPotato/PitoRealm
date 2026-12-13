using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private const long StreetTick = TimeSpan.TicksPerMillisecond * 100;
    private readonly record struct Site(BuildingView Building, WorldCatalogItem Profile, int Left, int Available);
    private readonly List<Site> movingSites = [];
    private uint[] siteFrame = [];
    private int lastSiteFrame = -2;
    private StreetLife? neighbours;
    private int lastRoadWidth;
    private Era lastEra;
    private long lastTick;
    private int socialTick;

    // Only animate the building layer at the native 10 fps. Pointer feedback and
    // moving vehicles can require additional frames between these updates.
    private void PaintBuildingMotion(TimeSpan elapsed)
    {
        if (movingSites.Count == 0)
            return;
        int frame = elapsed == TimeSpan.Zero ? -1 : (int)(elapsed.Ticks / StreetTick % 120);
        var area = canvas.Pixels.AsSpan(0, canvas.Width * WorldStatusTop);
        if (frame == lastSiteFrame)
        {
            siteFrame.AsSpan().CopyTo(area);
            return;
        }
        ResetBuildingGlow();
        foreach (Site site in movingSites)
        {
            if (frame < 0)
                PaintWorldBuilding(canvas, site.Building, site.Left, site.Available, WorldGround, true);
            else
                PaintMovingSite(site, frame);
        }
        CompositeBuildingGlow();
        if (siteFrame.Length != area.Length)
            siteFrame = new uint[area.Length];
        area.CopyTo(siteFrame);
        lastSiteFrame = frame;
    }

    private void PaintMovingSite(Site site, int frame)
    {
        EraSprite sprite = EraSprites[site.Building.CatalogId];
        // Use the same nearest-neighbour sample points as the static placement
        // preview. Keep space above the roof for vapour and in the lot for flags.
        double scale = Math.Min(1, Math.Min(site.Available / (double)sprite.Width,
            (WorldGround - 1) / (double)sprite.Height));
        int width = Math.Max(1, (int)Math.Round(sprite.Width * scale));
        int height = Math.Max(1, (int)Math.Round(sprite.Height * scale));
        int left = site.Left + (site.Available - width) / 2;
        const int inset = 4;
        int center = inset + sprite.Width / 2;
        worldArt.Clear();
        unlitWorldArt.Clear();
        DrawSite(site.Profile, center, frame + 7 * (left - inset), true, true, worldArt, unlitWorldArt);
        if (site.Profile.Art == BuildingArt.Pantry && paintedCity?.World?.Food is { } food)
        {
            int level = food.Capacity == 0 ? 0 : (int)decimal.Ceiling(food.Warehouse * 4 / food.Capacity);
            worldArt.Fill(center - 6, WorldGround - 5, 13, 4, 0xFF242A36);
            for (int n = 0; n < 4; n++)
                worldArt.Fill(center - 5 + n * 3, WorldGround - 4, 2, 2, n < level
                    ? (frame / 6 % 8 == n ? 0xFFFFF1B8 : 0xFFE6AF56) : 0xFF505567);
        }
        int yStart = Math.Max(0, WorldGround - (int)Math.Ceiling(WorldGround * scale));
        int xStart = Math.Max(site.Left, left - inset);
        int xEnd = Math.Min(site.Left + site.Available, left + width + inset);
        for (int y = yStart; y < WorldGround; y++)
        {
            int sy = WorldGround - ((2 * (WorldGround - y) - 1) * sprite.Height + 2 * height - 1) / (2 * height);
            for (int x = xStart; x < xEnd; x++)
            {
                int sx = inset + (int)Math.Floor((x - left + 0.5) * sprite.Width / width);
                uint pixel = worldArt.Get(sx, sy);
                if (pixel == 0)
                    continue;
                canvas.Set(x, y, Rgba.Over(pixel, canvas.Get(x, y)));
                if (unlitWorldArt.Get(sx, sy) == pixel)
                    StoreBuildingGlow(x, y, pixel);
            }
        }
    }

    private void PaintNeighbours(WorldView world, WorldStreet street, TimeSpan elapsed)
    {
        int width = Math.Min(canvas.Width - street.Left, street.Pitch * world.OwnedPlots);
        long tick = elapsed.Ticks / StreetTick;
        // Only the painter's copy changes. Event simulation still sees its original resident sample.
        if (world.Population > world.Residents.Count && personal.Count > 0)
        {
            var preferred = personal.Select(car => car.Settings.PreferredResidentId).OfType<int>().ToHashSet();
            if (preferred.Count > 0 && preferred.Any(id => world.Residents.All(r => r.Id != id)))
            {
                var visible = world.Residents.ToArray();
                foreach (int id in preferred)
                {
                    if (visible.Any(r => r.Id == id)) continue;
                    var driver = world.Garage.Drivers.FirstOrDefault(d => d.Id == id);
                    int slot = Array.FindLastIndex(visible, r => !preferred.Contains(r.Id));
                    if (driver != null && slot >= 0) visible[slot] = visible[slot] with { Id = id, KindId = driver.KindId };
                }
                world = world with { Residents = visible };
            }
        }
        if (neighbours == null || width != lastRoadWidth || lastEra != world.Era ||
            !SamePeople(neighbours.People, world.Residents))
        {
            ResetRide();
            nextRide = 15;
            var walkers = new StreetLife.Walker[world.Residents.Count];
            for (int i = 0; i < walkers.Length; i++)
            {
                WorldResidentView resident = world.Residents[i];
                ResidentPose pose = resident.PoseAt(world.ObservedAt);
                int x = Math.Clamp(street.At(pose.Position), street.Left + 6, street.Left + Math.Max(23, width) - 6);
                walkers[i] = new(resident.Id, x, pose.FacingRight ? 1 : -1, resident.KindId);
            }
            neighbours = new StreetLife(world.Era, width, walkers, (int)world.ObservedAt.ToUnixTimeSeconds(), street.Left);
            lastRoadWidth = width;
            lastEra = world.Era;
            lastTick = tick - 1;
            socialTick = -1;
        }
        // Preserve encounters across snapshot refreshes, but never replay long
        // stretches of missed frames after the desktop was hidden or suspended.
        for (long n = Math.Min(3, tick - lastTick); n > 0; n--)
        {
            RideStep(neighbours, ++socialTick, street.Left);
            neighbours.Step(socialTick);
        }
        lastTick = tick;
        Neighbours(neighbours, socialTick);
        Bubbles(neighbours, socialTick);
    }

    private static bool SamePeople(StreetLife.Walker[] walkers, IReadOnlyList<WorldResidentView> residents)
    {
        if (walkers.Length != residents.Count)
            return false;
        for (int i = 0; i < walkers.Length; i++)
            if (walkers[i].Id != residents[i].Id || walkers[i].Kind != residents[i].KindId)
                return false;
        return true;
    }
}
