using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

/// <summary>
/// Writes a PNG with every catalog item in each state and a sample city strip, over a light and a
/// dark background. Used to review the art without touching the desktop: PitoRealm.Desktop --preview file.png
/// </summary>
internal static class ScenePreview
{
    private const int Zoom = 3;

    public static void Save(string path)
    {
        PixelCanvas sheet = RenderSheet();
        int width2 = sheet.Width * Zoom;
        int height2 = sheet.Height * Zoom * 2;
        var output = new uint[width2 * height2];
        for (int y = 0; y < height2; y++)
        {
            int half = y / (sheet.Height * Zoom);
            int sourceY = y % (sheet.Height * Zoom) / Zoom;
            uint background = half == 0
                ? Lerp(0xFFDCE6F2, 0xFFB7C9DD, sourceY / (double)sheet.Height)
                : Lerp(0xFF1D2738, 0xFF0F151F, sourceY / (double)sheet.Height);
            for (int x = 0; x < width2; x++)
                output[y * width2 + x] = Rgba.Over(sheet.Pixels[sourceY * sheet.Width + x / Zoom], background);
        }

        BitmapSource image = BitmapSource.Create(width2, height2, 96, 96, PixelFormats.Bgra32, null, output, width2 * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using FileStream file = File.Create(path);
        encoder.Save(file);
    }

    /// <summary>
    /// The preview sheet at one pixel per art pixel, before backgrounds and zoom. The same build always
    /// draws the same pixels, so tests compare it with a stored baseline.
    /// </summary>
    public static PixelCanvas RenderSheet()
    {
        (Condition Condition, bool Lit)[] variants =
        [
            (Condition.Intact, true), (Condition.Damaged, true), (Condition.Severe, true),
            (Condition.Critical, true), (Condition.Ruined, true), (Condition.Intact, false),
            (Condition.Damaged, false), (Condition.Severe, false), (Condition.Critical, false)
        ];
        int sheetWidth = Math.Max(CityPainter.Width, 4 + CityPainter.EraArtCell * WorldRules.Catalog.Count);
        int worldStart = variants.Length;
        int landscapeStart = worldStart + variants.Length;
        int cityStart = landscapeStart + WorldRules.Eras.Count;
        var sheet = new PixelCanvas(sheetWidth, CityPainter.Height * (cityStart + 2));
        var painter = new CityPainter();
        for (int variant = 0; variant < variants.Length; variant++)
        {
            DrawTextureRow(Rules.Catalog, variant, variants[variant], world: false);
            DrawTextureRow(WorldRules.Catalog.Select(profile => profile.Building), worldStart + variant,
                variants[variant], world: true);
        }
        sheet.Outline(0x59000000);

        foreach (EraRule era in WorldRules.Eras)
        {
            var landscape = new PixelCanvas(sheet.Width, CityPainter.Height);
            const int ground = 30;
            CityPainter.PaintWorldLandscape(landscape, era.Era, ground);
            CityPainter.Road(landscape, 0, sheet.Width - 1, ground);
            CopyCityRow(landscape.Pixels, landscapeStart + (int)era.Era);
        }

        CopyCityRow(painter.Paint(DemoCity.Create(), sheet.Width), cityStart);
        CopyCityRow(painter.Paint(DemoCity.Fresh(), sheet.Width), cityStart + 1);
        return sheet;

        void DrawTextureRow(IEnumerable<CatalogItem> items, int row, (Condition Condition, bool Lit) variant, bool world)
        {
            int ground = row * CityPainter.Height + CityPainter.Ground;
            CityPainter.Road(sheet, 0, sheet.Width - 1, ground);
            int x = 2;
            foreach (CatalogItem item in items)
            {
                int width = world ? CityPainter.EraArtCell
                    : (item.Lots > 0 ? item.Lots * CityPainter.LotWidth - 1 : CityPainter.FacilityArtWidth(item.Id)) + 2;
                var building = new BuildingView(item.Id, item.Id, null, item.Lots, item.Load, item.Households,
                    variant.Condition, variant.Lit, null);
                painter.PaintWorldBuilding(sheet, building, x, width - 2, ground, variant.Lit);
                x += width;
            }
        }

        void CopyCityRow(uint[] scene, int row) =>
            Array.Copy(scene, 0, sheet.Pixels, sheet.Width * CityPainter.Height * row, scene.Length);
    }

    private static uint Lerp(uint from, uint to, double amount)
    {
        uint Channel(int shift) => (uint)Math.Round(((from >> shift) & 0xFF) * (1 - amount) + ((to >> shift) & 0xFF) * amount);
        return 0xFF000000 | (Channel(16) << 16) | (Channel(8) << 8) | Channel(0);
    }
}

/// <summary>Hand-built snapshots: most items and states at once, and an almost empty new city.</summary>
internal static class DemoCity
{
    /// <summary>K1 just started, K2 earned but not bought, K3 and K4 still locked.</summary>
    public static CitySnapshot Fresh()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        BuildingView Station(string catalogId, int district) =>
            new($"K{district}/{catalogId}", catalogId, null, 0, 0, 0, Condition.Intact, false, null, null);
        DistrictView District(int id, DistrictStatus status, int lots, params BuildingView[] buildings) =>
            new(id, status, Rules.Districts[id - 1].RequiredMinutes, Rules.Districts[id - 1].OpeningPrice, lots, 0, 6, 6, 0,
                status == DistrictStatus.Active, status == DistrictStatus.Active, 0, null, null, false, 0, 0, 0, buildings);
        DistrictView[] districts =
        [
            District(1, DistrictStatus.Planned, 3, Station("basic_power", 1), Station("basic_water", 1)),
            District(2, DistrictStatus.Available, 2),
            District(3, DistrictStatus.Locked, 0),
            District(4, DistrictStatus.Locked, 0)
        ];
        return new(now, new Coins(1, 0, 0), 400, false, null, null, districts, [], null, null, null, null, 1);
    }

    public static CitySnapshot Create()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        int next = 1;
        BuildingView Place(string catalogId, int? lot, Condition condition = Condition.Intact, bool operational = true,
            DateTimeOffset? highlight = null)
        {
            CatalogItem item = Rules.Catalog.First(entry => entry.Id == catalogId);
            return new($"b{next++:D12}", catalogId, lot, item.Lots, item.Load, item.Households, condition, operational,
                null, highlight);
        }
        DistrictView District(int id, bool power, bool water, bool low, int police, int army, params BuildingView[] buildings)
        {
            TimeSpan reserve = low ? TimeSpan.FromHours(7.5) : TimeSpan.FromHours(69);
            return new(id, DistrictStatus.Active, Rules.Districts[id - 1].RequiredMinutes, Rules.Districts[id - 1].OpeningPrice,
                8, buildings.Sum(building => building.Load), 6, 6, buildings.Sum(building => building.Households),
                power, water, (long)reserve.TotalMilliseconds, now + reserve, null, low, 1, police, army,
                [Place("basic_power", null, operational: power), Place("basic_water", null, operational: water), .. buildings]);
        }

        DistrictView[] districts =
        [
            District(1, true, true, false, 0, 0,
                Place("home_tin_shack", 0), Place("home_plank_hut", 1), Place("home_extended_wood", 2),
                Place("home_alley_clump", 3), Place("street_tree", 5), Place("street_lamps", 6), Place("home_brick", 7)),
            District(2, false, true, false, 1, 0,
                Place("utility_substation", null), Place("police_post", null, operational: false),
                Place("guard_outpost", null, operational: false),
                Place("home_old_midrise", 0, Condition.Damaged, false), Place("home_rowhouses", 2, operational: false),
                Place("market_rooftops", 4, Condition.Ruined, false), Place("tower_residential", 6, operational: false)),
            District(3, true, true, true, 4, 3,
                Place("utility_grid_upgrade", null), Place("police_hq", null), Place("guard_barracks", null),
                Place("tower_garden", 0), Place("tower_clock", 2), Place("civic_central_station", 4), Place("street_tree", 7)),
            District(4, true, true, false, 0, 0,
                Place("tower_twin", 0), Place("landmark_dawn", 3, highlight: now.AddMinutes(1)),
                Place("street_lamps", 7))
        ];
        var focus = new FocusView("demo", 30, FocusStatus.Running, now.AddMinutes(-17), null, 17 * 60_000,
            13 * 60_000 + 25_000, Currency.Copper);
        var incident = new IncidentView(1, "OUTER_PROBE", 2, now, now.AddHours(24), IncidentStatus.Warned, 3,
            [], [], false, 0);
        return new(now, new Coins(3, 1, 0), 2000, false, focus, null, districts, [], null, incident,
            new IncidentForecast(1, 1, false), null, 1);
    }
}
