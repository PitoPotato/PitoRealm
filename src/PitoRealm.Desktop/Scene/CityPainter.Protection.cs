using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private static readonly string[] PoliceCar =
    [
        ".....RB......",
        "...XXXXXX....",
        "..XSGSSGSX...",
        ".XWWWWWWWWXX.",
        "XWWBBBBWWWWXL",
        "XXTXXXXXXTXXX",
        "..T......T..."
    ];

    private static readonly string[] Helicopter =
    [
        "....RRRRRRRRRR.",
        "........D......",
        "..D...MMMMMMM..",
        ".DDDMMMMGGGGMM.",
        "..D...MMMGGGMMM",
        ".......MMMMMM..",
        ".......D...D...",
        "......DDDDDDD.."
    ];

    private static readonly string[] Shield = ["#####", "#...#", "#...#", ".#.#.", "..#.."];
    private readonly List<PatrolRoute> patrolRoutes = [];

    private static int DrawPoliceStation(PixelCanvas c, int x, int bottom, bool headquarters, bool lit)
    {
        int roof = bottom - (headquarters ? 9 : 7);
        c.Fill(x, roof + 1, 7, bottom - roof, 0xFF4E77A2);
        c.Fill(x + 6, roof + 1, 1, bottom - roof, 0xFF365676);
        c.Fill(x, roof, 7, 1, 0xFFA5BED1);
        c.Fill(x, bottom - 3, 7, 1, 0xFFE0E9EE);
        c.Fill(x + 2, bottom - 2, 3, 3, 0xFF233746);
        c.Fill(x + 2, bottom - 2, 3, 1, 0xFF6E8B9F);
        c.Set(x + 1, bottom - 2, lit ? Lit : Unlit);
        c.Set(x + 5, bottom - 2, lit ? Lit : Unlit);

        Shape(c, x + 2, roof + 1, ["###", "###", ".#."], lit ? 0xFFC6E7FF : 0xFF8295AA);
        c.Set(x + 3, roof + 2, 0xFF4E77A2);
        c.Set(x + 2, roof - 1, lit ? 0xFFEA7D76 : 0xFF6D747C);
        c.Set(x + 4, roof - 1, lit ? 0xFF74C8FF : 0xFF6D747C);
        if (headquarters)
            c.Set(x + 3, roof - 2, 0xFFD1E1EB);
        return roof - (headquarters ? 2 : 1);
    }

    private static int DrawArmyPost(PixelCanvas c, int x, int bottom, bool barracks, bool lit)
    {
        int top = bottom - (barracks ? 12 : 9);
        int roof = bottom - (barracks ? 7 : 5);
        c.Fill(x + 5, top, 1, roof - top, 0xFFACB5A7);
        uint banner = lit ? 0xFFE4BC77 : 0xFF888D76;
        c.Fill(x + 2, top, 3, 1, banner);
        c.Fill(x + 3, top + 1, 2, 1, banner);
        c.Fill(x, roof, 7, bottom - roof + 1, 0xFF83945F);
        c.Fill(x, roof, 7, 1, 0xFFB1BA86);
        c.Fill(x, roof + 1, 1, bottom - roof, 0xFF5D6D4A);
        c.Fill(x + 6, roof + 1, 1, bottom - roof, 0xFF5D6D4A);
        c.Fill(x + 2, bottom - 3, 3, 4, 0xFF384A39);
        c.Fill(x + 2, bottom - 3, 3, 1, 0xFFC4C8A3);
        c.Fill(x + 3, bottom - 2, 1, 3, 0xFF6D7E5B);
        if (barracks)
            c.Fill(x + 2, roof + 2, 3, 1, lit ? 0xFFF0CF8E : Unlit);
        return top;
    }

    private void PaintSafetyShield(int x, int y, bool protectedDistrict, bool warned)
    {
        uint color = warned ? WarningInk : protectedDistrict ? 0xFF86DCC6 : 0xFF84939B;
        Shape(canvas, x, y, Shield, color);
        if (warned)
            canvas.Fill(x + 2, y + 1, 1, 2, color);
        else if (protectedDistrict)
            canvas.Set(x + 2, y + 2, color);
    }

    private void AddPatrolRoute(DistrictView district, int left, int width, bool warned)
    {
        if (district.Status != DistrictStatus.Active)
            return;
        bool police = district.PolicePoints > 0 && district.Buildings.Any(building =>
            building.Operational && building.CatalogId is "police_post" or "police_hq");
        bool airPatrol = district.ArmyPoints > 0 && district.Buildings.Any(building =>
            building.Operational && building.Condition == Condition.Intact && building.CatalogId == "guard_barracks");
        if (police || airPatrol)
            patrolRoutes.Add(new(district.Id, left + 4, width - 8, police, airPatrol, warned));
    }

    private void PaintPatrols(TimeSpan elapsed)
    {
        foreach (PatrolRoute route in patrolRoutes)
        {
            if (route.Police)
            {
                var (x, facingRight) = PatrolPosition(route, PoliceCar[0].Length, elapsed.TotalSeconds * 25, route.District * 31);
                bool alternateLights = route.Warned && (int)(elapsed.TotalMilliseconds / 750) % 2 == 1;
                PaintVehicle(PoliceCar, x, StripGround - 4, facingRight, inSky: false, alternateLights);
            }
            if (route.AirPatrol)
            {
                var (x, facingRight) = PatrolPosition(route, Helicopter[0].Length, elapsed.TotalSeconds * 19, route.District * 59);
                bool shortRotor = (int)(elapsed.TotalMilliseconds / 160) % 2 == 1;
                PaintVehicle(Helicopter, x, 3, facingRight, inSky: true, shortRotor);
            }
        }
    }

    private static (int X, bool FacingRight) PatrolPosition(PatrolRoute route, int vehicleWidth, double travel, int phase)
    {
        int distance = route.Width - vehicleWidth;
        int cycle = distance * 2;
        int current = (int)((travel + phase) % cycle);
        bool right = current < distance;
        return (route.Left + (right ? current : cycle - current), right);
    }

    private void PaintVehicle(string[] art, int x, int y, bool right, bool inSky, bool alternate, bool translucentSky = false,
        bool occlude = true)
    {
        int width = art[0].Length;
        for (int row = 0; row < art.Length; row++)
        {
            for (int column = 0; column < width; column++)
            {
                int px = x + (right ? column : width - 1 - column);
                int py = y + row;
                if (inSky && occlude)
                {
                    uint scenery = canvas.Get(px, py);
                    if (translucentSky ? scenery >> 24 >= 0xC0 : scenery != stripBackdrop.Get(px, py))
                        continue;
                }

                uint color = art[row][column] switch
                {
                    'R' when inSky => alternate && (column < 6 || column > 11) ? 0 : 0xFFB5C6C4,
                    'R' => alternate ? 0xFFC75961 : 0xFFFF897F,
                    'B' => row == 0 ? (alternate ? 0xFFABEBFF : 0xFF62B9F5) : 0xFF4E83B7,
                    'W' => 0xFFDAE8ED,
                    'X' => 0xFF354A5D,
                    'S' => 0xFF92B4C3,
                    'G' => inSky ? 0xFF94C5BC : 0xFF5B7B90,
                    'L' => 0xFFFFE3A7,
                    'T' => 0xFF202834,
                    'D' => 0xFF62796E,
                    'M' => 0xFFB1BD86,
                    _ => 0
                };
                if (color != 0)
                    canvas.Set(px, py, color);
            }
        }
    }

    private sealed record PatrolRoute(int District, int Left, int Width, bool Police, bool AirPatrol, bool Warned);
}
