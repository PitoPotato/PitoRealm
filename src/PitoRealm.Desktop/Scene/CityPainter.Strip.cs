using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private const int StripGround = 29;
    private const int StatusTop = 32;
    private const int StatusText = 34;
    private const int MinimumDistrictWidth = 110;
    private const int DistrictGap = 2;
    private const int BuildingGap = 2;
    private const uint StatusBackground = 0xFF16252F;
    private const uint StatusBorder = 0xFF566D75;
    private const uint PowerInk = 0xFFFFD984;
    private const uint WarningInk = 0xFFFFA688;
    private const uint PoliceInk = 0xFF96D2FF;
    private const uint ArmyInk = 0xFFAAE2B5;

    private static readonly int MaxPolice = Rules.Catalog.Where(item => item.Kind == BuildingKind.Police)
        .Max(item => item.ServiceLevel);
    private static readonly int MaxArmy = Rules.Catalog.Where(item => item.Kind == BuildingKind.Army)
        .Max(item => item.ServiceLevel);
    private static readonly string[] Bolt = ["..##.", ".##..", "#####", "..##.", ".##.."];
    private static readonly string[] Drop = ["..#..", ".###.", ".###.", "#####", ".###."];
    private readonly PixelCanvas sprite = new(Rules.MaximumLots * LotWidth, Height);

    private void PaintStreet(CitySnapshot city, DemoRaidCue? raid)
    {
        residentRoutes.Clear();
        patrolRoutes.Clear();
        raidEffect = null;
        StreetDistrict[] districts = city.Districts
            .Where(district => district.Status is not (DistrictStatus.Locked or DistrictStatus.Available))
            .Select(district => new StreetDistrict(district))
            .ToArray();
        int baseWidth = districts.Length * MinimumDistrictWidth;
        int gapWidth = Math.Max(0, districts.Length - 1) * DistrictGap;
        int available = canvas.Width - PanelWidth - gapWidth - 4;
        int buildingGap = BuildingGap;
        if (districts.Length == Rules.Districts.Count &&
            districts.All(district => district.ArtWidth(BuildingGap) >= MinimumDistrictWidth))
        {
            int skyline = districts.Sum(district => district.ArtWidth(BuildingGap));
            int buildings = districts.Sum(district => district.Buildings.Length);
            buildingGap += Math.Clamp((available - skyline) / buildings, 0, 6);
        }
        int extra = districts.Sum(district => Math.Max(0, district.ArtWidth(buildingGap) - MinimumDistrictWidth));
        int extraBudget = Math.Min(extra, Math.Max(0, available - baseWidth));
        int left = PanelWidth;

        // Every opened district follows the last. A wider skyline gets more room when the monitor allows it.
        canvas.Fill(0, StatusTop, canvas.Width, Height - StatusTop, StatusBackground);
        Road(canvas, 0, canvas.Width - 1, StripGround);
        canvas.Transform(0, StripGround, canvas.Width, 3, pixel => Rgba.Fade(pixel, FutureRoad));
        int totalExtra = 0;
        int assignedExtra = 0;
        foreach (StreetDistrict district in districts)
        {
            totalExtra += Math.Max(0, district.ArtWidth(buildingGap) - MinimumDistrictWidth);
            int nextExtra = extra == 0 ? 0 : totalExtra * extraBudget / extra;
            int width = MinimumDistrictWidth + nextExtra - assignedExtra;
            assignedExtra = nextExtra;
            Road(canvas, Math.Max(0, left - DistrictGap), left + width - 1, StripGround);
            DemoRaidCue? districtRaid = raid?.DistrictId == district.View.Id ? raid : null;
            PaintStreetBuildings(district, city.Now, left, width, buildingGap, districtRaid);
            PaintStreetStatus(city, district.View, left, width, districtRaid);
            AddResidentRoute(district.View, left, width);
            AddPatrolRoute(district.View, left, width, city.PendingIncident?.DistrictId == district.View.Id);
            left += width + DistrictGap;
        }

        DistrictView? next = city.Districts.FirstOrDefault(district =>
            district.Status is DistrictStatus.Locked or DistrictStatus.Available);
        if (next is not null && left + 24 < canvas.Width)
        {
            string label = next.Status == DistrictStatus.Available ? $"K{next.Id}" : next.RequiredMinutes.ToString();
            int inside = Signpost(canvas, left + 4, PixelCanvas.TextWidth(label), StripGround);
            canvas.Text(inside, StripGround - 11, label, SignInk);
        }
    }

    private void PaintStreetBuildings(StreetDistrict district, DateTimeOffset now, int left, int width, int buildingGap,
        DemoRaidCue? raid)
    {
        int artWidth = district.ArtWidth(buildingGap);
        int artSpace = Math.Min(artWidth, width - BuildingGap);
        int cursor = 0;
        foreach (StreetBuilding street in district.Buildings)
        {
            BuildingView building = street.View;
            sprite.Clear();
            DrawBuilding(sprite, building.CatalogId, 0, street.SourceWidth, Bottom, building.Condition,
                building.Operational, building.HighlightUntil > now, Hash(building.Id));
            int start = left + 1 + cursor * artSpace / artWidth;
            int end = left + 1 + (cursor + street.Width) * artSpace / artWidth;
            int top = StripGround - street.Height;
            if (raid is { } cue && cue.BuildingId == building.Id)
            {
                int roof = building.Condition == Condition.Ruined ? StripGround - 6 : top;
                raidEffect = new((start + end) / 2, roof, cue.Stage);
            }
            for (int y = 0; y < street.Height; y++)
            {
                int sourceY = Bottom + 1 - street.SourceHeight + (2 * y + 1) * street.SourceHeight / (2 * street.Height);
                for (int x = start; x < end; x++)
                {
                    int sourceX = (2 * (x - start) + 1) * street.SourceWidth / (2 * (end - start));
                    uint pixel = sprite.Get(sourceX, sourceY);
                    if (pixel != 0)
                        canvas.Set(x, top + y, pixel);
                }
            }
            cursor += street.Width + buildingGap;
        }
    }

    private void PaintStreetStatus(CitySnapshot city, DistrictView district, int left, int width, DemoRaidCue? raid)
    {
        bool warned = raid is not null || city.PendingIncident?.DistrictId == district.Id;
        bool defending = district.Status == DistrictStatus.Active;
        int police = defending ? district.PolicePoints : 0;
        int army = defending ? district.ArmyPoints : 0;
        uint reserveInk = district.HasPower && !district.LowReserve ? PowerInk : WarningInk;
        string reserve = district.Status switch
        {
            DistrictStatus.Planned => "WAIT",
            DistrictStatus.Dormant => "SLEEP",
            _ => district.HasPower ? PowerRemaining(district.ReserveMilliseconds) : "OFF"
        };
        canvas.Fill(left, StatusTop, width, Height - StatusTop - 1, StatusBackground);
        canvas.Fill(left, StatusTop, width, 1, warned ? WarningInk : StatusBorder);
        canvas.Fill(left, StatusTop + 1, 1, Height - StatusTop - 2, StatusBorder);
        canvas.Text(left + 3, StatusText, $"K{district.Id}", Ink);
        Shape(canvas, left + 14, StatusText, Bolt, reserveInk);
        canvas.Text(left + 21, StatusText, reserve, reserveInk);
        if (district.HasPower && !district.HasWater)
            Shape(canvas, left + 47, StatusText, Drop, WarningInk);
        canvas.Text(left + 55, StatusText, $"PD {police}/{MaxPolice}", PoliceInk);
        uint armyInk = raid is { Stage: not DemoRaidStage.Approach } ? WarningInk : ArmyInk;
        canvas.Text(left + 80, StatusText, $"MIL {army}/{MaxArmy}", armyInk);
        if (warned || district.Buildings.Any(building => IsProtectionFacility(building.CatalogId)))
            PaintSafetyShield(left + 105, StatusText, police + army > 0, warned);
    }

    private static string PowerRemaining(long milliseconds)
    {
        TimeSpan time = TimeSpan.FromMilliseconds(milliseconds);
        if (time.TotalDays >= 1)
            return $"{time.Days}D {time.Hours:00}H";
        if (time.TotalHours >= 1)
            return $"{time.Hours}H {time.Minutes:00}M";
        return time.Minutes > 0 ? $"{time.Minutes}M" : "<1M";
    }

    private sealed record StreetDistrict(DistrictView View)
    {
        public StreetBuilding[] Buildings { get; } = View.Buildings
            .Where(building => building.Lot.HasValue || FacilitySlot(building.CatalogId).HasValue)
            .OrderBy(building => building.Lot ?? (Rules.MaximumLots + FacilitySlot(building.CatalogId)!.Value))
            .Select(building => new StreetBuilding(building))
            .ToArray();

        public int ArtWidth(int gap) => Buildings.Sum(building => building.Width + gap);
    }

    private sealed record StreetBuilding(BuildingView View)
    {
        public int SourceWidth => View.Lot.HasValue ? View.Lots * LotWidth - 1 : FacilityArtWidth(View.CatalogId);
        public int SourceHeight { get; } = Look(View.CatalogId).Height;
        public int Width => SourceHeight <= 9 || IsProtectionFacility(View.CatalogId)
            ? SourceWidth * 2 : SourceWidth + SourceWidth / 2;
        public int Height => IsProtectionFacility(View.CatalogId)
            ? SourceHeight * 3 / 2
            : Math.Min(StripGround - 1, SourceHeight <= 9 ? SourceHeight * 2 : SourceHeight + SourceHeight / 3);
    }
}
