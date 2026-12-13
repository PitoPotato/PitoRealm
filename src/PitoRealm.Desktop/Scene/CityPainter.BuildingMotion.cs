using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    // Coordinates refer to the original sprite. Move only the affected parts, so that
    // transparent pixels reveal the actual distant landscape instead of a flat patch.
    private void DrawSite(WorldCatalogItem site, int center, int frame, bool animate, bool powered = true,
        PixelCanvas? surface = null, PixelCanvas? lights = null)
    {
        PixelCanvas target = surface ?? canvas;
        string id = site.Building.Id;
        var sprite = EraSprites[id];
        var palette = EraMaterials[(int)site.Era];
        int left = center - sprite.Width / 2, top = WorldGround - sprite.Height;
        int tick = (frame + center * 7) % 120;
        const double turn = Math.Tau;
        double phase = tick * turn / 120;
        static int Round(double v) => (int)Math.Round(v);
        int wave = Round(Math.Sin(phase * 3));
        uint edge = palette.Outline, shade = palette.Shadow, lit = palette.Light, hot = palette.SecondaryLight;

        void Dot(int x, int y, uint color) => target.Set(left + x, top + y, color);
        void Light(int x, int y, uint color)
        {
            Dot(x, y, color);
            if (lights is null)
                StoreBuildingGlow(left + x, top + y, color);
            else
                lights.Set(left + x, top + y, color);
        }
        void Tint(int x, int y, uint color) =>
            Dot(x, y, Rgba.Over(color, target.Get(left + x, top + y)));
        void Box(int x, int y, int width, int height, uint color) =>
            target.Fill(left + x, top + y, width, height, color);

        if (site.Art == BuildingArt.Farm && animate && powered)
        {
            int sprinkle = (tick + 120) % 30;
            if (sprinkle < 14)
                Dot(2 + sprinkle, 1 + Math.Abs(7 - sprinkle) / 2, 0xFF99E3EC);
        }
        if (animate && powered)
        {
            if (id == "camp_hearth")
                Smoke(8, 5, 11, 0xFFC9AC98);
            if (id == "bronze_charcoal_kiln")
                Smoke(11, 2, 10, 0xFFD0B7A4);
            if (id == "industrial_plant")
                Smoke(25, 2, 5, 0xFFB8ACBA, 7);
        }

        for (int y = 0; y < sprite.Height; y++)
            for (int x = 0; x < sprite.Width; x++)
            {
                char mark = sprite.Rows[y][x];
                if (mark == '.') continue;
                int dx = x, dy = y;
                uint ink = palette.Color(mark, powered);
                if (site.Art == BuildingArt.Farm && animate && powered && mark is 'G' or 'o' or 'y')
                {
                    dy += (int)Math.Round(Math.Sin(phase * 3 + x * 0.4) * 0.65);
                    if (mark == 'G' && (tick + x * 3) % 43 == 0) ink = 0xFFFFEEAA;
                }
                bool emits = powered && mark is 'l' or 'e';
                if (animate && powered)
                {
                    // Part masks are local to a single sprite, never applied to the skyline.
                    switch (id)
                    {
                        case "camp_hearth" when y < 11: continue;
                        case "bronze_charcoal_kiln" when y < 2: continue;
                        case "stone_mammoth" when x is >= 19 and <= 23 && y >= 13 && mark is '#' or 'b':
                            dx += Round(Math.Sin(3 * phase + y * 0.26) * (y - 12) / 3.5);
                            break;
                        case "medieval_keep" when x >= 20 && y <= 2:
                            dy += Round(Math.Sin(phase * 6 - (x - 20) * 0.9) * (x - 20) / 4.4);
                            break;
                        case "industrial_barracks" when x < 26 && y is >= 1 and <= 3:
                            dy += Round(Math.Sin(phase * 5 - (26 - x) * 1.12) * (26 - x) / 3.5);
                            break;
                        case "medieval_mill" when (x - 15) * (x - 15) + (y - 12) * (y - 12) <= 24:
                            ink = (x - 15) * (x - 15) + (y - 12) * (y - 12) < 15 ? edge : shade;
                            break;
                        case "industrial_plant" when y < 2: continue;
                        case "future_hangar" when y < 9 && x < 26:
                            dx += Round(1.8 * Math.Sin(phase * 2));
                            dy += wave - 1;
                            break;
                        case "future_reactor" when y is >= 7 and <= 16 && x is >= 11 and <= 15:
                            dy += wave;
                            break;
                        case "modern_command" when x < 12 && y is >= 3 and <= 10: continue;
                    }

                    if (emits)
                    {
                        double level = 0.82 + 0.18 * Math.Sin(phase * 2 + x / 4 * 1.7 + y / 4);
                        if (id is "camp_shelter" or "camp_cave" or "bronze_foundry" or "bronze_charcoal_kiln")
                            level = 0.82 + 0.18 * Math.Sin(phase * 13 + x) + 0.1 * Math.Sin(phase * 19 + y);
                        if (id is "industrial_row" or "industrial_plant" or "modern_tower" or "medieval_home")
                            level = (tick + x / 4 * 29 + y / 3 * 13) % 120 < 32 ? 0.35 : 1;
                        if (id == "industrial_barracks" && y >= 14)
                            level = (tick / 6 + 5 - x / 4) % 5 == 0 ? 1 : 0.48;
                        if (id == "future_arcology")
                            level = (tick / 2 + 28 - x + y) % 10 < 3 ? 1.38 : 0.71;
                        if (id == "future_reactor" && mark == 'l' && (x < 10 || x > 16))
                            level = 0.70 + 0.35 * Math.Cos(2 * Math.Atan2(y - 11, x - 13) - phase * 6);
                        if (id == "modern_police" && y == 3)
                            level = (tick % 30) < 12 ? 1 : 0.4;
                        if (id == "future_spire")
                            level = 0.76 + 0.26 * Math.Sin(phase * 4 + y * 0.53);
                        ink = Rgba.Shade(ink, level);
                        emits = level > 0.58;
                    }
                }
                if (emits) Light(dx, dy, ink);
                else Dot(dx, dy, ink);
            }
        if (!animate || !powered) return;

        switch (id)
        {
            case "camp_shelter":
                // Hide flap pulled back and released as a shadow passes inside.
                int flap = tick is >= 68 and < 95 ? 1 : 0;
                for (int y = 8; y <= 12; y++)
                    Dot(8 + (y - 8) / 2 + flap, y, palette.Roof);
                if (flap == 1) Light(7, 10, hot);
                break;
            case "camp_hearth":
                for (int x = -3; x <= 3; x++)
                {
                    int height = 3 + Round((3 - Math.Abs(x)) * 1.55 + 1.1 * Math.Sin(phase * 11 + x * 2.6) + 0.8 * Math.Sin(phase * 15 - x));
                    for (int i = 0; i < height; i++)
                    {
                        int drift = Round(Math.Sin(phase * 5 + i * 0.7) * i / 5);
                        Light(7 + x + drift, 10 - i, i < height * 0.52 ? lit : i == height - 1 ? 0xFFFF7650 : hot);
                    }
                }
                Embers(7, 6, 10);
                break;
            case "camp_watch":
                // A little lookout peers from one side of the wooden platform to the other.
                int watch = 9 + Round(1.7 * Math.Sin(phase));
                Box(watch - 1, 6, 2, 2, edge);
                Dot(watch + (tick > 30 && tick < 90 ? -1 : 0), 7, 0xFFF6CB98);
                break;
            case "camp_cave":
                if (tick % 60 < 54) { Light(10, 10, 0xFFFFCF77); Light(12, 10, 0xFFFFCF77); }
                break;
            case "camp_woodpile": Bird(8, 0); break;
            case "stone_home": Smoke(11, 1, 10, 0xFFBDD5CE); break;
            case "stone_workshop":
                int hammer = tick % 24;
                int lift = hammer < 10 ? Round(hammer * 0.4) : hammer < 13 ? 13 - hammer : 0;
                for (int i = 0; i < 4; i++) Dot(7 + i, 9 - lift * i / 4, palette.Secondary);
                Box(9, 8 - lift, 2, 2, shade);
                Box(9, 8 - lift, 2, 1, palette.Trim);
                if (hammer is >= 13 and <= 17)
                {
                    Dot(10 + (hammer - 12) / 2, 21 - hammer, lit);
                    Dot(9 - (hammer - 12) / 2, 22 - hammer, hot);
                }
                break;
            case "stone_mammoth":
                Dot(19, 7, tick % 40 == 0 ? palette.Roof : edge);
                if (tick % 40 != 0) Dot(20, 7, lit);
                if (tick is >= 20 and < 36 or >= 79 and < 92)
                {
                    Box(16, 6, 2, 4, palette.Secondary);
                    Dot(15, 8, palette.Roof);
                }
                break;
            case "stone_store":
                int gap = Math.Clamp(Math.Min(tick - 28, 68 - tick) / 3, 0, 3);
                Box(7, 16 - gap, 3, gap, edge);
                if (gap > 0) Box(7, 15 - gap, 3, 1, palette.Trim);
                if (gap == 3) Light(8, 15, lit);
                break;
            case "stone_woodcamp": Bird(8, 0); break;
            case "bronze_home": Smoke(7, 0, 9, 0xFFE6C59A); break;
            case "bronze_foundry":
                Smoke(14, 0, 10, 0xFFCD9F92);
                Embers(5, 12, 6);
                if (tick % 15 < 8) Light(15 + tick % 3, 13, lit);
                break;
            case "bronze_wall": Pennant(13, 0); break;
            case "bronze_hall":
                int bell = Round(Math.Sin(phase * 6) * Math.Max(0, 1 - tick % 60 / 30d) * 2);
                Box(10, 10, 5, 3, edge);
                Box(11 + bell, 10, 2, 3, palette.Highlight);
                Box(10 + bell, 12, 4, 1, lit);
                Light(12 + bell, 13, hot);
                break;
            case "bronze_charcoal_kiln": Embers(10, 1, 9); break;
            case "medieval_home":
                if (tick is > 20 and < 60)
                {
                    int cat = tick is > 28 and < 52 ? 9 : 10;
                    Box(7, cat, 3, 2, shade);
                    Dot(7, cat - 1, shade); Dot(9, cat - 1, shade);
                    if (tick is not (37 or 38)) { Dot(7, cat, lit); Dot(9, cat, lit); }
                }
                break;
            case "medieval_mill":
                for (int spoke = 0; spoke < 6; spoke++)
                {
                    double a = spoke * turn / 6 + phase * 2;
                    for (int r = 1; r <= 5; r++)
                    {
                        int x = 15 + Round(Math.Cos(a) * r), y = 12 + Round(Math.Sin(a) * r);
                        Dot(x, y, r == 5 ? palette.Trim : palette.Wall);
                    }
                }
                Box(14, 11, 3, 3, palette.Trim);
                Dot(15, 12, palette.Roof);
                for (int i = 0; i < 3; i++) Dot(10 + (i * 4 + tick / 2) % 11, 18, palette.Highlight);
                break;
            case "medieval_keep":
                if (tick is >= 22 and < 80)
                    Box(10, 20, 5, Math.Clamp(Math.Min(tick - 22, 80 - tick) / 3, 0, 4), palette.Roof);
                break;
            case "medieval_hall":
                if (tick % 60 < 21) Glint(11, 8, tick % 60);
                break;
            case "medieval_oil_press":
                int depth = Round(1 + Math.Sin(phase * 4));
                Box(7, 7, 5, 5, edge);
                Box(9, 7, 1, depth + 1, palette.Wall);
                Box(7, 8 + depth, 5, 1, palette.Trim);
                Light(10, 11, hot);
                break;
            case "industrial_row":
                Smoke(2, 5, 12, 0xFFADACB6); Smoke(18, 6, 9, 0xFFE3CDB7);
                break;
            case "industrial_plant":
                if (tick % 30 < 9) Embers(25, 1, 3);
                break;
            case "industrial_shelter":
                Smoke(10, 2, 9, 0xFFB0B8BD);
                if (tick % 30 < 15) Light(11, 9, lit);
                break;
            case "modern_tower":
                int floor = 22 - Round((0.5 + 0.5 * Math.Sin(phase)) * 15);
                Box(17, floor, 2, 2, palette.Trim);
                Light(17, floor, hot);
                if (tick % 40 < 6) Light(14, 0, 0xFFFF979A);
                break;
            case "modern_grid":
                for (int i = 0; i < 2; i++)
                {
                    int level = (tick / 3 + 4 * i) % 8;
                    Box(3 + i * 6, 17 + i * 2 - level, 3, 1, hot);
                    Dot(4 + i * 6, 17 + i * 2 - level, lit);
                }
                break;
            case "modern_police":
                if (tick % 30 >= 12 && tick % 30 < 24) Box(8, 3, 2, 1, 0xFF7DCEFF);
                break;
            case "modern_command":
                // Sample backwards to avoid gaps in the thin aerial.
                double angle = Math.Sin(phase * 2) * 0.34;
                for (int y = 0; y <= 11; y++)
                    for (int x = -3; x < 15; x++)
                    {
                        int u = 5 + Round((x - 5) * Math.Cos(angle) + (y - 11) * Math.Sin(angle));
                        int v = 11 + Round((y - 11) * Math.Cos(angle) - (x - 5) * Math.Sin(angle));
                        if (u < 0 || u >= 12 || v < 3 || v > 10) continue;
                        char material = sprite.Rows[v][u];
                        if (material is 'l') Light(x, y, lit);
                        else if (material != '.') Dot(x, y, palette.Color(material, true));
                    }
                if (tick % 40 < 12) Glint(21, 0, tick % 40);
                break;
            case "modern_shelter":
                int slide = Math.Clamp(Math.Min(tick - 21, 92 - tick) / 4, 0, 3);
                if (slide > 0)
                {
                    Box(3, 14 - slide, 4, slide, palette.Shadow);
                    Box(3, 14 - slide, 4, 1, hot);
                }
                break;
            case "future_arcology":
                if (tick % 40 < 12) Glint(13, 1, tick % 40);
                break;
            case "future_reactor":
                for (int i = 0; i < 2; i++)
                {
                    double a = phase * 3 + i * Math.PI;
                    int x = 13 + Round(Math.Cos(a) * 9), y = 11 + Round(Math.Sin(a) * 9);
                    Light(x, y, 0xFFFFFFFF);
                    Light(x + 1, y, lit);
                }
                break;
            case "future_hangar":
                int tx = Round(1.8 * Math.Sin(phase * 2));
                for (int n = 0; n < 2; n++)
                {
                    int nozzle = 12 + n * 10 + tx;
                    Light(nozzle, 7 + wave, 0xFFAAF5FC);
                    if ((tick + n) % 3 != 0) Dot(nozzle, 8 + wave, hot);
                }
                break;
            case "future_dome":
                int scan = tick % 60 - 14;
                for (int y = 2; y < 14; y++)
                    for (int k = 0; k < 3; k++)
                    {
                        int x = scan - y / 2 + k;
                        if ((uint)x < sprite.Width && sprite.Rows[y][x] is 'b' or 't')
                            Tint(x, y, k == 1 ? 0xCCA9FFE8 : 0x6681FFFA);
                    }
                break;
            case "future_spire":
                for (int i = 0; i < 3; i++)
                {
                    int j = (tick / 2 + i * 10) % 30;
                    int x = 15 + Round(12 * Math.Cos(j * turn / 30));
                    int y = 18 - j / 2;
                    Light(x, y, i == 0 ? lit : hot);
                }
                break;
        }

        void Smoke(int x, int y, int height, uint color, int drift = 4)
        {
            for (int i = 0; i < 4; i++)
            {
                double u = (tick + x * 3 + i * 10) % 40 / 40d;
                int px = x + Round(drift * u + Math.Sin(phase * 3 + u * 5) * 1.2);
                int py = y - 1 - Round(height * u);
                uint vapor = Rgba.Fade(color, 0.67 * (1 - u));
                int r = u < 0.24 ? 0 : u < 0.58 ? 1 : 2;
                for (int k = -r; k <= r + 1; k++) Tint(px + k, py, vapor);
                if (r > 0) for (int k = -r + 1; k <= r; k++) Tint(px + k, py - 1, vapor);
            }
        }
        void Embers(int x, int y, int height)
        {
            for (int i = 0; i < 3; i++)
            {
                int f = (tick + i * 7) % 20;
                if (f >= 16) continue;
                int dx = Round(Math.Sin(phase * 6 + i * 2) * 1.5) + i - 1;
                Tint(x + dx, y - f * height / 17, Rgba.Fade(i == 0 ? lit : hot, 1 - f / 19d));
            }
        }
        void Bird(int x, int y)
        {
            int hop = tick % 60;
            x += hop < 30 ? -1 : 1;
            y -= 2 + (hop is 0 or 1 or 30 or 31 ? 2 : 0);
            Box(x - 1, y, 3, 2, 0xFF453347);
            Dot(x - 2, y - 1, edge); Dot(x + 1, y - 1, edge);
            Dot(x + 2, y, palette.Highlight);
            Dot(x, y + 1, 0xFFFFA869);
            Dot(x + 1, y, 0xFFFFEDD0);
            if (hop is 0 or 1 or 30 or 31) Box(x - 1, y - 2, 2, 2, edge);
        }
        void Pennant(int x, int y)
        {
            Box(x, y - 6, 1, 6, edge);
            for (int i = 1; i <= 6; i++)
            {
                int bend = Round(Math.Sin(phase * 5 - i * 0.82));
                Box(x + i, y - 5 + bend, 1, 4 - (i + 1) / 2, palette.Accent);
                Dot(x + i, y - 6 + bend, palette.Trim);
            }
        }
        void Glint(int x, int y, int t)
        {
            if (t >= 14) return;
            int radius = Math.Min(t, 14 - t) / 2;
            Light(x, y, 0xFFFFF8E2);
            for (int i = 1; i <= radius; i++)
            {
                uint c = Rgba.Fade(lit, 0.8 / i);
                Tint(x - i, y, c); Tint(x + i, y, c); Tint(x, y - i, c); Tint(x, y + i, c);
            }
        }
    }
}
