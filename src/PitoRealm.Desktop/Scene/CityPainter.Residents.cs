using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private const int HouseholdsPerWalker = 4;
    private const int MaximumWalkers = 8;
    private static readonly uint[] Coats = [0xFFFF997F, 0xFF82D6C9, 0xFFFFCF79, 0xFFC0A8FA, 0xFF8FC6FA];
    private static readonly uint[] Skin = [0xFFF6C39A, 0xFFB57656, 0xFFE4A47D];
    private static readonly uint[] Hair = [0xFF654537, 0xFF352733, 0xFF92533B, 0xFF323D54];
    private readonly List<ResidentRoute> residentRoutes = [];

    private void AddResidentRoute(DistrictView district, int left, int width)
    {
        if (district.Status != DistrictStatus.Active || district.OccupiedHouseholds == 0)
            return;

        int count = Math.Min(MaximumWalkers,
            (district.OccupiedHouseholds + HouseholdsPerWalker - 1) / HouseholdsPerWalker);
        residentRoutes.Add(new(district.Id, left + 3, width - 11, count));
    }

    private void PaintResidents(TimeSpan elapsed)
    {
        foreach (ResidentRoute route in residentRoutes)
        {
            int cycle = route.Distance * 2;
            for (int lane = 0; lane < 2; lane++)
            {
                for (int index = lane; index < route.Count; index += 2)
                {
                    int seed = route.Id * 17 + index;
                    int speed = 8 + seed % 4;
                    double offset = index * cycle / (double)route.Count + route.Id * 23;
                    int position = (int)((offset + elapsed.TotalSeconds * speed) % cycle);
                    bool right = position < route.Distance;
                    int x = route.Left + (right ? position : cycle - position);
                    int foot = (int)(elapsed.TotalMilliseconds / 180 + index) % 4;
                    DrawResident(x, StripGround + lane - 7, seed, right, foot);
                }
            }
        }
    }

    private static readonly Dictionary<string, ResidentKind> ResidentLooks =
        WorldRules.ResidentKinds.ToDictionary(kind => kind.Id, StringComparer.Ordinal);

    private void DrawResident(int x, int y, int seed, bool right, int step, string? kindId = null,
        ResidentActivity activity = ResidentActivity.Walking, uint? uniform = null)
        => PaintResident(canvas, x, y, seed, right, step, kindId, activity, uniform);

    internal static PixelCanvas ResidentPortrait(string kindId)
    {
        var portrait = new PixelCanvas(14, 13);
        PaintResident(portrait, 4, 3, 0, true, 1, kindId, ResidentActivity.Resting);
        return portrait;
    }

    private static void PaintResident(PixelCanvas target, int x, int y, int seed, bool right, int step, string? kindId,
        ResidentActivity activity, uint? uniform = null)
    {
        const uint edge = 0xFF202633;
        ResidentKind? kind = kindId is not null ? ResidentLooks.GetValueOrDefault(kindId) : null;
        uint coat = uniform ?? (kind?.Era switch
        {
            Era.Primitive => 0xFFD2A16D, Era.Stone => 0xFFB2BA8B, Era.Bronze => 0xFFD69760,
            Era.Medieval => 0xFFAE8BD1, Era.Industrial => 0xFF93A9BA,
            Era.Modern => 0xFF83C8DF, Era.Future => 0xFF8DE5CC,
            _ => Coats[seed % Coats.Length]
        });
        uint skin = Skin[seed % Skin.Length];
        uint hair = Hair[seed % Hair.Length];
        bool specialist = kind?.CopperCost > 1;
        bool moving = activity is ResidentActivity.Walking or ResidentActivity.Running;
        bool stride = moving && step is 0 or 2;
        if (activity == ResidentActivity.Running && stride)
            y--;

        target.Fill(x + 1, y, 3, 1, hair);
        target.Fill(x, y + 1, 5, 3, edge);
        target.Fill(x + 1, y + 1, 3, 2, skin);
        target.Set(x + (right ? 1 : 3), y + 1, hair);
        target.Set(x + (right ? 3 : 1), y + 2, edge);
        target.Fill(x + 1, y + 3, 3, 2, coat);
        target.Set(x + (right ? 4 : 0),
            y + (activity == ResidentActivity.Greeting ? 1 : activity == ResidentActivity.Talking || moving && step < 2 ? 3 : 4), skin);
        if (specialist)
        {
            uint trim = kind!.Era >= Era.Industrial ? 0xFFF3E8CF : Rgba.Shade(coat, 0.68);
            switch (kind.Era)
            {
                case Era.Primitive or Era.Stone:
                    target.Set(x + (right ? 0 : 4), y - 1, trim);
                    target.Fill(x + 1, y + 1, 3, 1, coat);
                    break;
                case Era.Bronze or Era.Medieval:
                    target.Fill(x + 1, y - 1, 3, 2, trim);
                    target.Set(x + (right ? 0 : 4), y + 2, coat);
                    break;
                case Era.Industrial or Era.Modern:
                    target.Fill(x, y, 5, 1, trim);
                    break;
                case Era.Future:
                    target.Fill(x + 1, y + 1, 3, 2, 0xFF2E515C);
                    target.Set(x + (right ? 3 : 1), y + 1, 0xFFC0F8FB);
                    break;
            }
            target.Set(x + 2, y + 4, trim);
        }
        else if (kind?.Era == Era.Future)
            target.Fill(x + 1, y + 2, 3, 1, 0xFF9FF3EF);
        target.Fill(x + 1, y + 5, 3, 1, edge);
        target.Set(x + (stride ? 0 : 1), y + 6, edge);
        target.Set(x + (stride ? 4 : 3), y + 6, edge);
        if (activity == ResidentActivity.Talking && (seed + step / 2) % 2 == 0)
        {
            target.Fill(x, y - 5, 5, 3, 0xFFF3E8CF);
            target.Set(x + (right ? 3 : 1), y - 2, 0xFFF3E8CF);
            target.Set(x + 1, y - 4, edge);
            target.Set(x + 3, y - 4, edge);
        }
    }

    private sealed record ResidentRoute(int Id, int Left, int Distance, int Count);
}
