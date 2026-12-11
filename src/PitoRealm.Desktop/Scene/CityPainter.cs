using System.Globalization;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

/// <summary>
/// Draws a snapshot as a full-width strip with a fixed 40-pixel scene height.
/// </summary>
/// <remarks>
/// The wallpaper uses a continuous street, while the sidebar shows the selected district's lots.
/// </remarks>
internal sealed partial class CityPainter
{
    public const int Width = 480;
    public const int Height = 40;
    public const int StripHeightDip = 80;
    public const int NeighborhoodWidth = 128;
    public const int Ground = 36;
    public const int LotWidth = 10;
    private const int FacilityWidth = 4;
    private const int ProtectionWidth = 7;
    private const int Bottom = Ground - 1;
    private const int PanelWidth = 24;
    private const int DistrictWidth = 112;
    private const int FacilityPitch = 5;
    private const int LotOffset = 32;

    private const uint Shadow = 0x59000000;
    private const uint Sidewalk = 0xFFA3A7AD;
    private const uint SidewalkSeam = 0xFF8E9399;
    private const uint Asphalt = 0xFF3A3E45;
    private const uint Curb = 0xFF272A30;
    private const uint EmptyLot = 0xB0FFFFFF;
    private const uint Stake = 0xFFE3D3B0;
    private const uint SignPost = 0xFF6B4A2E;
    private const uint SignBoard = 0xFFEADFC4;
    private const uint SignInk = 0xFF3A2A1A;
    private const int SignTop = Ground - 12;
    private const double FutureRoad = 0.3;
    private const uint Lit = 0xFFFFD45C;
    private const uint Unlit = 0xFF2B3440;
    private const uint Door = 0xFF3E2A1A;
    // Mid grey, so the empty progress bar shows on light and dark wallpapers alike.
    private const uint Track = 0xB06E7782;
    private const uint Gold = 0xFFFFC857;
    private const uint Ink = 0xFFF4F4F4;

    private static readonly int[] Milestones = [360, 900, 1800, 1980];

    private PixelCanvas canvas = new(Width, Height);
    private readonly PixelCanvas neighborhood = new(NeighborhoodWidth, Height);
    private PixelCanvas stripBackdrop = CreateStripBackdrop(Width);
    private uint[] streetFrame = new uint[Width * Height];
    private CitySnapshot? paintedCity;
    private DemoRaidCue? paintedRaid;

    public bool HasAnimation => residentRoutes.Count > 0 || patrolRoutes.Count > 0 ||
        raidEffect?.Stage is DemoRaidStage.Approach or DemoRaidStage.Impact || worldHasMotion;

    /// <summary>Paints the snapshot. The returned buffer is reused by the next call.</summary>
    public uint[] Paint(CitySnapshot city, int width = Width, TimeSpan elapsed = default, DemoRaidCue? raid = null)
    {
        if (canvas.Width != width)
        {
            canvas = new PixelCanvas(width, Height);
            stripBackdrop = CreateStripBackdrop(width);
            streetFrame = new uint[width * Height];
            paintedCity = null;
        }
        if (!ReferenceEquals(city, paintedCity) || raid != paintedRaid)
        {
            worldHasMotion = city.World is { } world && (world.Population > 0 || world.Event is not null);
            worldFrameAt = elapsed;
            if (city.World is { } currentWorld)
            {
                combatMotion.Observe(currentWorld.Event, elapsed);
                residentRoutes.Clear();
                patrolRoutes.Clear();
                raidEffect = null;
                if (!SameWorldScenery(paintedCity, city, currentWorld))
                {
                    PaintWorld(city, currentWorld);
                    canvas.Pixels.CopyTo(streetFrame, 0);
                }
                PaintWorldStatus(city.Districts[0], currentWorld);
                int statusStart = canvas.Width * WorldStatusTop;
                canvas.Pixels.AsSpan(statusStart).CopyTo(streetFrame.AsSpan(statusStart));
            }
            else
            {
                combatMotion.Observe(null, elapsed);
                canvas.Clear();
                PaintStreet(city, raid);
                PaintPanel(canvas, city);
                canvas.Outline(Shadow);
                for (int index = 0; index < canvas.Pixels.Length; index++)
                    streetFrame[index] = Rgba.Over(canvas.Pixels[index], stripBackdrop.Pixels[index]);
            }
            paintedCity = city;
            paintedRaid = raid;
        }
        streetFrame.CopyTo(canvas.Pixels, 0);
        if (city.World is { } timeline)
        {
            PaintWorldActors(city, timeline, elapsed);
            return canvas.Pixels;
        }
        PaintResidents(elapsed);
        PaintPatrols(elapsed);
        if (raidEffect is { } effect)
            PaintRaidEffect(canvas, effect, elapsed);
        return canvas.Pixels;
    }

    private static PixelCanvas CreateStripBackdrop(int width)
    {
        var c = new PixelCanvas(width, Height);
        c.Fill(0, 0, width, Height, 0xFF1E2C38);
        c.Fill(0, 22, width, 18, 0xFF303F49);
        c.Fill(0, 31, width, 9, 0xFF405650);
        for (int x = 0; x < width; x += 160)
        {
            c.Fill(x + 6, 17, 40, 5, 0xFF303F49);
            c.Fill(x + 62, 13, 58, 9, 0xFF303F49);
            c.Fill(x + 3, 28, 24, 3, 0xFF405650);
            c.Fill(x + 42, 27, 44, 4, 0xFF405650);
            c.Fill(x + 111, 28, 49, 3, 0xFF405650);
        }
        c.Fill(0, 0, width, 1, 0xFF465962);
        c.Fill(0, Height - 1, width, 1, 0xFF151E26);
        return c;
    }

    public uint[] PaintNeighborhood(CitySnapshot city, DistrictView district, DemoRaidCue? raid = null)
    {
        neighborhood.Fill(0, 0, NeighborhoodWidth, Height, 0xFF1E2C38);
        neighborhood.Fill(0, 20, NeighborhoodWidth, 20, 0xFF303F49);
        neighborhood.Fill(4, 15, 38, 7, 0xFF303F49);
        neighborhood.Fill(58, 12, 32, 9, 0xFF303F49);
        neighborhood.Fill(88, 16, 35, 8, 0xFF303F49);
        neighborhood.Fill(0, 30, NeighborhoodWidth, 10, 0xFF405650);
        neighborhood.Fill(0, 27, 26, 4, 0xFF405650);
        neighborhood.Fill(35, 26, 38, 5, 0xFF405650);
        neighborhood.Fill(92, 27, 36, 4, 0xFF405650);
        PaintDistrict(neighborhood, city, district, 8, DistrictWidth, raid);
        return neighborhood.Pixels;
    }

    private static void PaintDistrict(PixelCanvas c, CitySnapshot city, DistrictView district, int left, int width,
        DemoRaidCue? raid)
    {
        bool opened = district.Status is not (DistrictStatus.Locked or DistrictStatus.Available);
        int lots = left + LotOffset;

        // The whole street is always there, faint where study time has not reached yet, so even a new
        // city reads as a strip across the screen.
        Road(c, left, left + width - 1, Ground);
        c.Transform(left, Ground, width, 4, pixel => Rgba.Fade(pixel, FutureRoad));
        if (!opened && district.Lots == 0)
        {
            int minutes = Rules.Districts.First(rule => rule.Id == district.Id).RequiredMinutes;
            string label = minutes.ToString(CultureInfo.InvariantCulture);
            int inside = Signpost(c, left + 3, PixelCanvas.TextWidth(label));
            c.Text(inside, SignTop + 1, label, SignInk);
            return;
        }

        // The solid road grows with the lots unlocked by study time.
        Road(c, left, Math.Max(lots + district.Lots * LotWidth - 1, lots - 2), Ground);

        var occupied = new bool[Math.Max(district.Lots, 0)];
        if (opened)
        {
            foreach (BuildingView building in district.Buildings)
            {
                if (building.Lot is not { } first)
                    continue;
                for (int lot = first; lot < first + building.Lots && lot < occupied.Length; lot++)
                    occupied[lot] = true;
            }
        }
        for (int lot = 0; lot < occupied.Length; lot++)
        {
            if (occupied[lot])
                continue;
            // A free lot: two survey stakes with a dotted line between them.
            int start = lots + lot * LotWidth;
            c.Fill(start, Bottom - 1, 1, 2, Stake);
            c.Fill(start + LotWidth - 2, Bottom - 1, 1, 2, Stake);
            for (int dot = 2; dot < LotWidth - 2; dot += 2)
                c.Set(start + dot, Bottom, EmptyLot);
        }

        if (!opened)
        {
            // Earned but not yet bought: shown faintly, with a coin on the sign to say it can be bought.
            c.Transform(left, 0, width, Height, pixel => Rgba.Fade(pixel, 0.35));
            int inside = Signpost(c, left + 3, 4);
            Shape(c, inside, SignTop + 1, [".##.", "####", "####", "####", ".##."], 0xFFD9824B);
            return;
        }

        foreach (BuildingView building in district.Buildings)
        {
            bool highlight = building.HighlightUntil is { } until && until > city.Now;
            uint seed = Hash(building.Id);
            if (building.Lot is { } lot)
            {
                DrawBuilding(c, building.CatalogId, lots + lot * LotWidth, building.Lots * LotWidth - 1, Bottom,
                    building.Condition, building.Operational, highlight, seed);
            }
            else if (FacilitySlot(building.CatalogId) is { } slot)
            {
                int offset = 1 + slot * FacilityPitch + (slot == 4 ? ProtectionWidth - FacilityWidth : 0);
                int x = left + offset;
                int artWidth = FacilityArtWidth(building.CatalogId);
                DrawBuilding(c, building.CatalogId, x, artWidth, Bottom,
                    building.Condition, building.Operational, highlight, seed);
                if (raid is { } cue && cue.BuildingId == building.Id)
                {
                    int roof = building.Condition == Condition.Ruined ? Bottom - 5 : Ground - Look(building.CatalogId).Height;
                    PaintRaidEffect(c, new(x + artWidth / 2, roof, cue.Stage), TimeSpan.Zero);
                }
            }
        }

        if (district.Status == DistrictStatus.Dormant)
            c.Transform(left, 0, width, Ground, pixel => Rgba.Shade(pixel, 0.55));
        StatusIcons(c, city, district, left + 1, raid is not null);
    }

    private static int? FacilitySlot(string catalogId) => catalogId switch
    {
        "basic_power" => 0,
        "basic_water" => 1,
        "utility_substation" or "utility_grid_upgrade" => 2,
        "police_post" or "police_hq" => 3,
        "guard_outpost" or "guard_barracks" => 4,
        _ => null
    };

    public static int FacilityArtWidth(string catalogId) =>
        IsProtectionFacility(catalogId) ? ProtectionWidth : FacilityWidth;

    private static bool IsProtectionFacility(string catalogId) => FacilitySlot(catalogId) is 3 or 4;

    /// <summary>Draws a small wooden sign standing on the sidewalk. Returns where its content starts.</summary>
    private static int Signpost(PixelCanvas c, int x, int contentWidth, int ground = Ground)
    {
        int top = ground - 12;
        int width = contentWidth + 4;
        c.Fill(x + width / 2, top + 7, 1, ground - top - 7, SignPost);
        c.Fill(x, top, width, 7, SignPost);
        c.Fill(x + 1, top + 1, width - 2, 5, SignBoard);
        return x + 2;
    }

    public static void Road(PixelCanvas c, int from, int to, int ground)
    {
        for (int x = from; x <= to; x++)
        {
            c.Set(x, ground, x % 5 == 0 ? SidewalkSeam : Sidewalk);
            c.Set(x, ground + 1, Asphalt);
            c.Set(x, ground + 2, Asphalt);
            c.Set(x, ground + 3, Curb);
        }
    }

    private static void StatusIcons(PixelCanvas c, CitySnapshot city, DistrictView district, int x, bool demoAlert)
    {
        var icons = new List<(string[] Shape, uint Color)>();
        if (district.Status is DistrictStatus.Active or DistrictStatus.Recovering)
        {
            if (!district.HasPower)
                icons.Add((["..#", ".#.", "###", ".#.", "#.."], 0xFFFFC83D));
            if (!district.HasWater)
                icons.Add(([".#.", ".#.", "###", "###", ".#."], 0xFF5BB6FF));
            if (district.HasPower && district.HasWater && district.LowReserve)
                icons.Add((["###", "#.#", ".#.", "#.#", "###"], 0xFFFFA040));
        }
        if (demoAlert || city.PendingIncident?.DistrictId == district.Id)
            icons.Add(([".#.", ".#.", ".#.", "...", ".#."], 0xFFFF4D4D));
        if (district.Status == DistrictStatus.Dormant)
            icons.Add((["###", "..#", ".#.", "#..", "###"], 0xFFB8C4CC));

        for (int index = 0; index < icons.Count; index++)
            Shape(c, x + index * FacilityPitch, 1, icons[index].Shape, icons[index].Color);
    }

    private static void Shape(PixelCanvas c, int x, int y, string[] rows, uint color)
    {
        for (int row = 0; row < rows.Length; row++)
        {
            for (int column = 0; column < rows[row].Length; column++)
            {
                if (rows[row][column] == '#')
                    c.Set(x + column, y + row, color);
            }
        }
    }

    private static void PaintPanel(PixelCanvas c, CitySnapshot city)
    {
        // Vertical bar: progress of total study time toward the next district or the last lots.
        long minutes = city.CompletedFocusMinutes;
        int previous = 0;
        double progress = 1;
        foreach (int next in Milestones)
        {
            if (minutes < next)
            {
                progress = (minutes - previous) / (double)(next - previous);
                break;
            }
            previous = next;
        }
        const int bottom = StripGround;
        const int barHeight = bottom - 5;
        c.Fill(2, 5, 2, barHeight, Track);
        int filled = (int)Math.Round(barHeight * progress);
        c.Fill(2, bottom - filled, 2, filled, Gold);

        if (city.ActiveFocus is not { } focus)
            return;
        uint coin = focus.RewardCurrency switch
        {
            Currency.Gold => 0xFFFFC83D,
            Currency.Silver => 0xFFC9D1D9,
            _ => 0xFFD9824B
        };
        Shape(c, 7, 12, [".##.", "####", "####", ".##."], coin);
        c.Set(8, 13, Rgba.Shade(coin, 1.25));
        c.Text(6, 19, Clock(focus.ClockMilliseconds), focus.GuardPaused ? Gold : Ink);
        if (focus.IsStopwatch)
            return;
        double done = 1 - focus.ClockMilliseconds / (focus.TargetMinutes * 60_000.0);
        c.Fill(6, 26, 17, 1, Track);
        c.Fill(6, 26, (int)Math.Round(17 * Math.Clamp(done, 0, 1)), 1, Gold);
    }

    private static string Clock(long milliseconds)
    {
        var remaining = TimeSpan.FromMilliseconds(milliseconds);
        return remaining.TotalHours >= 1
            ? $"{(int)remaining.TotalHours}:{remaining.Minutes:00}"
            : $"{remaining.Minutes:00}:{remaining.Seconds:00}";
    }

    /// <summary>Draws one catalog item with its left edge at <paramref name="x"/>, standing on <paramref name="bottom"/>.</summary>
    public static void DrawBuilding(PixelCanvas c, string catalogId, int x, int width, int bottom,
        Condition condition, bool lit, bool highlight, uint seed)
    {
        if (condition == Condition.Ruined)
        {
            Rubble(c, catalogId, x, width, bottom, seed);
            return;
        }
        int top = DrawIntact(c, catalogId, x, bottom, lit, highlight);
        if (condition == Condition.Damaged)
            Crack(c, x, top, width, bottom, seed);
    }

    private static int DrawIntact(PixelCanvas c, string id, int x, int b, bool lit, bool highlight)
    {
        uint window = lit ? Lit : Unlit;
        switch (id)
        {
            case "home_tin_shack":
                c.Fill(x + 1, b - 4, 7, 5, 0xFFB68157);
                c.Fill(x + 7, b - 4, 1, 5, 0xFF82563E);
                c.Fill(x, b - 5, 9, 1, 0xFF6F939A);
                c.Fill(x, b - 6, 6, 1, 0xFF98BAC1);
                c.Fill(x, b - 7, 3, 1, 0xFFBDD4D7);
                c.Fill(x + 2, b - 3, 2, 2, window);
                c.Fill(x + 6, b - 2, 1, 3, Door);
                return b - 7;

            case "home_plank_hut":
                c.Fill(x + 1, b - 4, 7, 5, 0xFFDBA56F);
                c.Fill(x + 7, b - 4, 1, 5, 0xFF9B6748);
                c.Fill(x, b - 5, 9, 1, 0xFF9D4E3C);
                c.Fill(x + 1, b - 6, 7, 1, 0xFFC46C51);
                c.Fill(x + 3, b - 7, 3, 1, 0xFFD98A66);
                c.Fill(x + 2, b - 3, 2, 2, window);
                c.Fill(x + 5, b - 2, 1, 3, Door);
                return b - 7;

            case "home_extended_wood":
                c.Fill(x + 1, b - 5, 6, 6, 0xFFCC925D);
                c.Fill(x, b - 6, 8, 1, 0xFF826453);
                c.Fill(x + 1, b - 7, 6, 1, 0xFFA68263);
                c.Fill(x + 2, b - 8, 4, 1, 0xFFBD9977);
                c.Fill(x + 6, b - 3, 3, 1, 0xFF826453);
                c.Fill(x + 7, b - 2, 2, 3, 0xFF966748);
                c.Fill(x + 2, b - 4, 3, 2, window);
                c.Fill(x + 4, b - 1, 2, 2, Door);
                return b - 8;

            case "home_alley_clump":
                c.Fill(x + 1, b - 4, 8, 5, 0xFFB7AA8D);
                c.Fill(x, b - 5, 10, 1, 0xFF729BA3);
                c.Fill(x + 1, b - 6, 7, 1, 0xFF94B6BB);
                c.Fill(x + 3, b - 7, 3, 1, 0xFFB1CED0);
                c.Fill(x + 2, b - 3, 2, 2, window);
                c.Fill(x + 6, b - 2, 1, 3, Door);
                c.Fill(x + 10, b - 3, 8, 4, 0xFFD5A176);
                c.Fill(x + 9, b - 4, 10, 1, 0xFF9E4A35);
                c.Fill(x + 11, b - 5, 6, 1, 0xFFBA6D50);
                c.Fill(x + 12, b - 2, 2, 2, window);
                c.Fill(x + 16, b - 2, 1, 3, Door);
                return b - 7;

            case "street_tree":
                c.Fill(x + 4, b - 3, 1, 4, 0xFF6B4A2B);
                c.Fill(x + 3, b - 8, 3, 1, 0xFF4E9A48);
                c.Fill(x + 2, b - 7, 5, 3, 0xFF4E9A48);
                c.Fill(x + 3, b - 4, 3, 1, 0xFF3F8540);
                c.Set(x + 3, b - 7, 0xFF6CBB5E);
                c.Set(x + 4, b - 7, 0xFF6CBB5E);
                c.Fill(x + 6, b - 1, 3, 1, 0xFF8A6A44);
                c.Set(x + 6, b, 0xFF5A4630);
                c.Set(x + 8, b, 0xFF5A4630);
                return b - 8;

            case "street_lamps":
                foreach (int pole in new[] { x + 2, x + 7 })
                {
                    c.Fill(pole, b - 6, 1, 7, 0xFF4D5560);
                    c.Fill(pole - 1, b - 7, 3, 1, lit ? 0xFFFFE08A : 0xFF6D747C);
                    if (lit)
                        c.Set(pole, b - 6, 0xFFFFF4C2);
                }
                return b - 7;

            case "market_rooftops":
                (uint Color, uint Goods)[] stalls = [(0xFFD9483B, 0xFFE8C547), (0xFF3B76D9, 0xFFE07A3F), (0xFF3FA34D, 0xFFD9483B)];
                for (int index = 0; index < stalls.Length; index++)
                {
                    int stall = x + 1 + index * 6;
                    c.Fill(stall, b - 2, 5, 3, 0xFF9C7A52);
                    c.Fill(stall, b - 4, 1, 2, 0xFF6B5236);
                    c.Fill(stall + 4, b - 4, 1, 2, 0xFF6B5236);
                    for (int stripe = 0; stripe < 5; stripe++)
                        c.Fill(stall + stripe, b - 6, 1, 2, stripe % 2 == 0 ? stalls[index].Color : 0xFFF2EEE6);
                    c.Set(stall + 1, b - 3, stalls[index].Goods);
                    c.Set(stall + 3, b - 3, 0xFFF0D9A0);
                    c.Set(stall + 2, b - 4, window);
                }
                return b - 6;

            case "home_brick":
                c.Fill(x + 1, b - 12, 7, 13, 0xFFA5523C);
                for (int row = b - 12; row <= b; row += 2)
                {
                    for (int column = x + 1 + (row / 2 % 2) * 2; column <= x + 7; column += 4)
                        c.Set(column, row, 0xFF8E4433);
                }
                c.Fill(x + 1, b - 13, 7, 1, 0xFF7E3B2C);
                c.Fill(x + 2, b - 11, 2, 2, window);
                c.Fill(x + 5, b - 11, 2, 2, window);
                c.Fill(x + 2, b - 7, 2, 2, window);
                c.Fill(x + 5, b - 7, 2, 2, window);
                c.Fill(x + 4, b - 5, 4, 1, 0xFF3E3E3E);
                c.Fill(x + 2, b - 3, 1, 2, window);
                c.Fill(x + 4, b - 2, 2, 3, Door);
                return b - 13;

            case "home_old_midrise":
                c.Fill(x + 1, b - 14, 15, 15, 0xFFC8B89D);
                c.Fill(x + 1, b - 15, 15, 1, 0xFF9C8E78);
                c.Fill(x + 3, b - 17, 3, 2, 0xFF8B9096);
                for (int floor = 0; floor < 3; floor++)
                {
                    for (int column = x + 2; column <= x + 11; column += 3)
                        c.Fill(column, b - 13 + floor * 3, 2, 2, window);
                }
                c.Fill(x + 2, b - 3, 2, 2, window);
                c.Fill(x + 11, b - 3, 2, 2, window);
                c.Fill(x + 7, b - 2, 2, 3, Door);
                for (int step = 0; step < 14; step++)
                    c.Set(x + 16 + step / 2 % 2, b - step, 0xFF6F6A60);
                return b - 17;

            case "home_rowhouses":
                uint[] fronts = [0xFFE6D3A3, 0xFF7FB3A8, 0xFFE0907A];
                for (int index = 0; index < fronts.Length; index++)
                {
                    int front = x + 1 + index * 6;
                    c.Fill(front, b - 10, 6, 11, fronts[index]);
                    c.Fill(front, b - 10, 1, 11, Rgba.Shade(fronts[index], 0.82));
                    c.Fill(front, b - 11, 6, 1, 0xFF6B4B3E);
                    c.Fill(front + 1, b - 12, 4, 1, 0xFF6B4B3E);
                    c.Fill(front + 2, b - 13, 2, 1, 0xFF6B4B3E);
                    c.Fill(front + 1, b - 8, 1, 2, window);
                    c.Fill(front + 4, b - 8, 1, 2, window);
                    c.Fill(front + 1, b - 5, 1, 2, window);
                    c.Fill(front + 4, b - 5, 1, 2, window);
                    c.Fill(front + 2, b - 2, 2, 3, Door);
                }
                return b - 13;

            case "civic_central_station":
                c.Fill(x + 1, b - 9, 27, 10, 0xFFD9CDB8);
                c.Fill(x + 1, b - 10, 27, 1, 0xFF5E6B78);
                c.Fill(x + 3, b - 11, 23, 1, 0xFF5E6B78);
                c.Fill(x + 7, b - 12, 15, 1, 0xFF5E6B78);
                c.Fill(x + 13, b - 8, 3, 3, 0xFFF4F1E8);
                c.Set(x + 14, b - 7, 0xFF2B2B2B);
                c.Set(x + 14, b - 8, 0xFF2B2B2B);
                c.Fill(x + 11, b - 4, 7, 5, 0xFF3A3530);
                c.Set(x + 11, b - 4, 0xFFD9CDB8);
                c.Set(x + 17, b - 4, 0xFFD9CDB8);
                foreach (int column in new[] { x + 3, x + 6, x + 22, x + 25 })
                    c.Fill(column, b - 7, 1, 5, window);
                for (int rail = x; rail < x + 29; rail += 2)
                    c.Set(rail, b + 2, 0xFF8F8A80);
                return b - 12;

            case "tower_residential":
            {
                int tower = x + 3;
                c.Fill(tower, b - 25, 12, 26, 0xFF4F86B8);
                GlassWindows(c, tower, 12, b - 24, b - 3, window);
                c.Fill(tower, b - 26, 12, 1, 0xFF3C6A92);
                c.Fill(tower, b - 27, 9, 1, 0xFF3C6A92);
                c.Fill(tower, b - 28, 6, 1, 0xFF3C6A92);
                c.Fill(tower, b - 29, 3, 1, 0xFF3C6A92);
                c.Fill(tower + 5, b - 2, 2, 3, 0xFF26323D);
                return b - 29;
            }

            case "tower_garden":
            {
                int tower = x + 3;
                c.Fill(tower, b - 28, 12, 29, 0xFF4E9C9A);
                GlassWindows(c, tower, 12, b - 27, b - 3, window);
                foreach (int terrace in new[] { b - 24, b - 18, b - 12, b - 6 })
                {
                    c.Fill(tower - 1, terrace, 14, 1, 0xFF5DAE4F);
                    c.Set(tower - 1, terrace - 1, 0xFF7CCB63);
                    c.Set(tower + 12, terrace - 1, 0xFF7CCB63);
                    c.Set(tower + 5, terrace - 1, 0xFF7CCB63);
                }
                c.Fill(tower, b - 29, 12, 1, 0xFF5DAE4F);
                c.Fill(tower + 2, b - 30, 2, 1, 0xFF7CCB63);
                c.Set(tower + 8, b - 30, 0xFF7CCB63);
                c.Fill(tower + 5, b - 2, 2, 3, 0xFF26323D);
                return b - 30;
            }

            case "tower_clock":
            {
                int tower = x + 5;
                c.Fill(tower, b - 26, 8, 27, 0xFFCBB892);
                c.Fill(tower, b - 18, 8, 1, 0xFFA8946B);
                c.Fill(tower, b - 9, 8, 1, 0xFFA8946B);
                c.Fill(tower + 2, b - 24, 4, 4, 0xFFF4F1E8);
                c.Set(tower + 3, b - 23, 0xFF2B2B2B);
                c.Set(tower + 3, b - 22, 0xFF2B2B2B);
                c.Set(tower + 4, b - 22, 0xFF2B2B2B);
                c.Fill(tower + 3, b - 15, 2, 3, window);
                c.Fill(tower + 3, b - 6, 2, 2, window);
                c.Fill(tower + 3, b - 2, 2, 3, Door);
                c.Fill(tower, b - 27, 8, 1, 0xFF7A4A3A);
                c.Fill(tower + 1, b - 28, 6, 1, 0xFF7A4A3A);
                c.Fill(tower + 2, b - 29, 4, 1, 0xFF7A4A3A);
                c.Fill(tower + 3, b - 31, 2, 2, 0xFF7A4A3A);
                return b - 31;
            }

            case "tower_twin":
                foreach (int tower in new[] { x + 4, x + 17 })
                {
                    c.Fill(tower, b - 31, 8, 32, 0xFF8FA3B5);
                    GlassWindows(c, tower, 8, b - 30, b - 3, window);
                    c.Fill(tower + 1, b - 32, 6, 1, 0xFF6F8394);
                    c.Fill(tower + 4, b - 34, 1, 2, 0xFF6F8394);
                }
                c.Fill(x + 12, b - 18, 5, 2, 0xFF6F8394);
                return b - 34;

            case "tower_crown":
            {
                int tower = x + 7;
                c.Fill(tower, b - 29, 15, 30, 0xFF3F4C66);
                GlassWindows(c, tower, 15, b - 28, b - 3, window);
                c.Fill(tower, b - 20, 15, 1, 0xFFE2B33C);
                c.Fill(tower, b - 10, 15, 1, 0xFFE2B33C);
                c.Fill(tower, b - 30, 15, 1, 0xFFE2B33C);
                foreach (int spike in new[] { tower, tower + 4, tower + 10, tower + 14 })
                    c.Fill(spike, b - 32, 1, 2, 0xFFE2B33C);
                c.Fill(tower + 7, b - 34, 1, 4, 0xFFE2B33C);
                return b - 34;
            }

            case "landmark_dawn":
            {
                c.Fill(x + 4, b - 5, 31, 6, 0xFFE0D8C8);
                for (int column = x + 6; column <= x + 31; column += 3)
                    c.Fill(column, b - 3, 2, 2, window);
                int tower = x + 15;
                c.Fill(tower, b - 28, 9, 23, 0xFFF1EDE4);
                c.Fill(tower + 4, b - 28, 1, 23, 0xFFE2B33C);
                for (int row = b - 26; row <= b - 8; row += 3)
                {
                    c.Set(tower + 2, row, window);
                    c.Set(tower + 6, row, window);
                }
                c.Fill(tower + 1, b - 29, 7, 1, 0xFFF1EDE4);
                c.Fill(tower + 2, b - 30, 5, 1, 0xFFF1EDE4);
                c.Fill(tower + 3, b - 31, 3, 1, 0xFFF1EDE4);
                c.Fill(tower + 4, b - 33, 1, 2, 0xFFE2B33C);
                uint beacon = highlight ? 0xFFFFB347 : lit ? 0xFFF5D58A : 0xFF8A8A8A;
                c.Set(tower + 4, b - 34, beacon);
                if (highlight)
                {
                    c.Set(tower + 3, b - 34, 0xC0FFB347);
                    c.Set(tower + 5, b - 34, 0xC0FFB347);
                    c.Set(tower + 4, b - 35, 0xC0FFD27F);
                    c.Set(tower + 2, b - 35, 0x80FFD27F);
                    c.Set(tower + 6, b - 35, 0x80FFD27F);
                }
                return b - 35;
            }

            case "basic_power":
            {
                uint bolt = lit ? 0xFFFFD23F : 0xFF3A3F47;
                c.Fill(x, b - 4, 4, 5, 0xFF6B7280);
                c.Set(x + 2, b - 3, bolt);
                c.Set(x + 1, b - 2, bolt);
                c.Set(x + 2, b - 2, bolt);
                c.Set(x + 1, b - 1, bolt);
                c.Set(x, b - 5, 0xFFB0B7C0);
                c.Set(x + 3, b - 5, 0xFFB0B7C0);
                return b - 5;
            }

            case "basic_water":
                c.Fill(x, b - 2, 1, 3, 0xFF5B4B3A);
                c.Fill(x + 3, b - 2, 1, 3, 0xFF5B4B3A);
                c.Fill(x + 1, b - 1, 2, 1, 0xFF5B4B3A);
                c.Fill(x, b - 6, 4, 4, lit ? 0xFF5AA0D6 : 0xFF7C8A96);
                c.Fill(x + 1, b - 7, 2, 1, 0xFF3E6E96);
                return b - 7;

            case "utility_substation":
            case "utility_grid_upgrade":
            {
                int height = id == "utility_grid_upgrade" ? 11 : 8;
                c.Fill(x + 1, b - height + 1, 2, height, 0xFF9AA3AD);
                for (int step = 0; step < height; step++)
                    c.Set(x + 1 + step % 2, b - step, 0xFF6E7780);
                c.Fill(x, b - height + 2, 4, 1, 0xFF9AA3AD);
                if (id == "utility_grid_upgrade")
                    c.Fill(x, b - height + 5, 4, 1, 0xFF9AA3AD);
                return b - height + 1;
            }

            case "police_post":
            case "police_hq":
                return DrawPoliceStation(c, x, b, headquarters: id == "police_hq", lit);

            case "guard_outpost":
            case "guard_barracks":
                return DrawArmyPost(c, x, b, barracks: id == "guard_barracks", lit);

            default:
                c.Fill(x + 1, b - 5, 7, 6, 0xFF888888);
                return b - 5;
        }
    }

    private static void GlassWindows(PixelCanvas c, int left, int width, int top, int bottom, uint window)
    {
        for (int row = top; row <= bottom; row += 3)
        {
            for (int column = left + 1; column < left + width - 1; column += 2)
                c.Set(column, row, window);
        }
    }

    private static void Crack(PixelCanvas c, int x, int top, int width, int bottom, uint seed)
    {
        int height = bottom - top + 1;
        c.Transform(x, top, width, Math.Max(1, height / 6), pixel => Rgba.Shade(pixel, 0.7));
        int column = x + 1 + (int)(seed % (uint)Math.Max(1, width - 2));
        for (int row = top + 1; row <= top + Math.Max(2, height * 2 / 3); row++)
        {
            if (c.Get(column, row) >> 24 == 0xFF)
                c.Set(column, row, 0xFF231E1B);
            column = Math.Clamp(column + (int)(Mix(seed, row) % 3) - 1, x, x + width - 1);
        }
        for (int piece = 0; piece < Math.Max(1, width / 5); piece++)
            c.Set(x + (int)(Mix(seed, piece + 97) % (uint)width), bottom, 0xFF6F6A64);
    }

    private static void Rubble(PixelCanvas c, string id, int x, int width, int bottom, uint seed)
    {
        (uint wall, int tall) = Look(id);
        int stub = Math.Clamp(tall / 3, 2, 10);
        int stubX = x + 1 + (int)(seed % (uint)Math.Max(1, width - 3));
        c.Fill(stubX, bottom - stub + 1, 1, stub, Rgba.Shade(wall, 0.72));
        int second = Math.Max(1, stub - 1 - (int)(seed >> 5) % 2);
        c.Fill(stubX + 1, bottom - second + 1, 1, second, Rgba.Shade(wall, 0.6));

        for (int column = x + 1; column < x + width - 1; column++)
        {
            int pile = 1 + (int)(Mix(seed, column) % 3);
            for (int level = 0; level < pile; level++)
            {
                uint color = (column + level) % 3 == 0 ? 0xFF6F6A64 : level == 0 ? 0xFF57534F : Rgba.Shade(wall, 0.55);
                c.Set(column, bottom - level, color);
            }
        }
    }

    private static (uint Wall, int Height) Look(string id) => id switch
    {
        "home_tin_shack" => (0xFFB68157, 8),
        "home_plank_hut" => (0xFFDBA56F, 8),
        "home_extended_wood" => (0xFFCC925D, 9),
        "home_alley_clump" => (0xFFB7AA8D, 8),
        "street_tree" => (0xFF4E9A48, 9),
        "street_lamps" => (0xFF4D5560, 8),
        "market_rooftops" => (0xFF9C7A52, 7),
        "home_brick" => (0xFFA5523C, 14),
        "home_old_midrise" => (0xFFC8B89D, 18),
        "home_rowhouses" => (0xFFE6D3A3, 14),
        "civic_central_station" => (0xFFD9CDB8, 13),
        "tower_residential" => (0xFF4F86B8, 30),
        "tower_garden" => (0xFF4E9C9A, 31),
        "tower_clock" => (0xFFCBB892, 32),
        "tower_twin" => (0xFF8FA3B5, 35),
        "tower_crown" => (0xFF3F4C66, 35),
        "landmark_dawn" => (0xFFF1EDE4, 36),
        "basic_power" => (0xFF6B7280, 6),
        "basic_water" => (0xFF5AA0D6, 8),
        "utility_substation" => (0xFF9AA3AD, 8),
        "utility_grid_upgrade" => (0xFF9AA3AD, 11),
        "police_post" => (0xFF4E77A2, 9),
        "police_hq" => (0xFF4E77A2, 12),
        "guard_outpost" => (0xFF83945F, 10),
        "guard_barracks" => (0xFF83945F, 13),
        _ => (0xFF8A9099, 7)
    };

    private static uint Hash(string text)
    {
        uint hash = 2166136261;
        foreach (char character in text)
            hash = (hash ^ character) * 16777619;
        return hash;
    }

    private static uint Mix(uint seed, int value)
    {
        uint mixed = seed ^ (uint)value * 0x9E3779B1;
        mixed ^= mixed >> 15;
        mixed *= 0x2C1B3C6D;
        mixed ^= mixed >> 12;
        return mixed;
    }
}
