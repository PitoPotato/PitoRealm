using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    internal static void PaintWorldLandscape(PixelCanvas target, Era era, int ground) =>
        new Panorama(target.Width, era).Paint(target, ground);

    private static PixelCanvas CreateStripBackdrop(int width)
    {
        var backdrop = new PixelCanvas(width, Height);
        backdrop.Fill(0, StripGround, width, Height - StripGround, 0xFF20313E);
        new Panorama(width, null).Paint(backdrop, StripGround);
        return backdrop;
    }

    /// <summary>
    /// A continuous skyline with landmarks positioned relative to the whole screen.
    /// Heights are in native pixels measured up from the road.
    /// </summary>
    private sealed class Panorama
    {
        private const int SceneHeight = 30;
        private readonly Era? era;
        private readonly PixelCanvas canvas;
        private readonly Random random;
        private readonly Palette colors;

        private sealed record Palette(uint Sky, uint Mist, uint Far, uint SunSide, uint Mid, uint Front, uint Light, uint Gleam);

        // Era order, followed by the opaque backdrop for classic cities.
        private static readonly Palette[] Palettes =
        [
            new(0x99696889, 0xB5FFBD77, 0x89BB7971, 0x99DE9365, 0x97955348, 0xB0443845, 0xBBFFE398, 0xBAFFC072),
            new(0x99618EAF, 0xB6A2E4EA, 0x89668BA7, 0x919FCEDE, 0x99436884, 0xAC234860, 0xB6E4F8F5, 0xA7BCE8EB),
            new(0x9998587A, 0xB6FFB262, 0x92BD7262, 0x96E09155, 0xA2845046, 0xB1443C49, 0xBBFFEB9C, 0xB6FFC168),
            new(0x9952698B, 0xB4B4E4C3, 0x947F9F9E, 0x92A3C7AC, 0x9F455878, 0xAC254653, 0xBFFFE2A0, 0xB7A8DBCF),
            new(0x99746974, 0xBBE89965, 0x8EB47E6D, 0x91D5875C, 0x9B5E434B, 0xB0353948, 0xBBFFCA7B, 0xB2F19B61),
            new(0x99405E96, 0xB6FFA092, 0x8C817DA9, 0x889791BC, 0x9F495D89, 0xB322385D, 0xBBFFDC99, 0xBBA2E6EF),
            new(0x99553697, 0xBAAB8CFA, 0x897961AE, 0x919772CF, 0x9B364283, 0xB1203059, 0xB994FFEF, 0xB5CBCDFF),
            new(0xFF1C2E3C, 0xFF6D7787, 0xFF425469, 0xFF526879, 0xFF31495A, 0xFF1F343F, 0xFFCAAB81, 0xFF7194A0)
        ];

        internal Panorama(int width, Era? era)
        {
            this.era = era;
            int index = era is null ? Palettes.Length - 1 : (int)era.Value;
            canvas = new PixelCanvas(Math.Max(Width, width), SceneHeight);
            colors = Palettes[index];
            // Stable detail when buildings or power change and the scenery is repainted.
            random = new Random(647 + index);
        }

        internal void Paint(PixelCanvas target, int ground)
        {
            for (int y = 0; y < SceneHeight; y++)
            {
                double depth = (y + 1) / (double)SceneHeight;
                uint sky = Mix(colors.Sky, colors.Mist, depth * depth);
                if (era is not null)
                    sky = Rgba.Fade(sky, 0.93 * Math.Pow(depth, 1.45));
                canvas.Fill(0, y, canvas.Width, 1, sky);
            }

            switch (era)
            {
                case Era.Primitive: Savannah(); break;
                case Era.Stone: Alpine(); break;
                case Era.Bronze: Bronze(); break;
                case Era.Medieval: MiddleAges(); break;
                case Era.Industrial: Mill(); break;
                case Era.Modern: Bay(); break;
                case Era.Future: Tomorrow(); break;
                case null: OldTown(); break;
            }

            // Narrow building portraits show a crop at the same pixel scale as the street.
            int crop = Round((canvas.Width - target.Width) * (era == Era.Primitive ? 0.60 : 0.68));
            int top = ground - SceneHeight;
            if (top > 0)
                target.Fill(0, 0, target.Width, top, 0);
            for (int y = Math.Max(0, top); y < ground; y++)
                Array.Copy(canvas.Pixels, (y - top) * canvas.Width + crop, target.Pixels, y * target.Width, target.Width);
        }

        private int XAt(double fraction) => Round(canvas.Width * fraction);
        private static int Round(double n) => (int)Math.Round(n);
        private int RandomInt(int min, int max) => random.Next(min, max + 1);
        private void Dot(int x, int h, uint color) => canvas.Set(x, SceneHeight - h, color);
        private void Box(int x, int h, int width, int height, uint color) => canvas.Fill(x, SceneHeight - h, width, height, color);

        private static uint Mix(uint a, uint b, double t)
        {
            t = Math.Clamp(t, 0, 1);
            uint C(int s) => (uint)Round((1 - t) * (a >> s & 255) + t * (b >> s & 255)) << s;
            return C(0) | C(8) | C(16) | C(24);
        }

        private void Glow(int x, int h, int radius, uint color, double strength)
        {
            for (int row = 1; row <= SceneHeight; row++)
                for (int col = Math.Max(0, x - radius); col <= Math.Min(canvas.Width - 1, x + radius); col++)
                {
                    double d = Math.Pow((col - x) / (double)radius, 2) + Math.Pow((row - h) * 2.4 / radius, 2);
                    if (d < 1)
                        Dot(col, row, Mix(canvas.Get(col, SceneHeight - row), color, strength * (1 - Math.Sqrt(d))));
                }
        }

        private void Disk(int x, int h, int radius, uint light, uint shade)
        {
            for (int i = -radius; i <= radius; i++)
            {
                int a = (int)Math.Sqrt((radius + 0.35) * (radius + 0.35) - i * i);
                Box(x - a, h - i, a * 2 + 1, 1, Mix(light, shade, 0.5 + 0.5 * i / radius));
            }
        }

        private void Sun(double fraction, int h, int radius, bool moon = false)
        {
            int x = XAt(fraction);
            uint color = moon ? 0xB4FCF8E6 : colors.Light;
            Glow(x, h, radius * 9, color, 0.62);
            Disk(x, h, radius, color, moon ? colors.Gleam : Mix(colors.Light, colors.Mist, 0.4));
            if (!moon)
            {
                Box(x - radius - 5, h - 2, radius + 4, 1, Mix(colors.Light, colors.Mist, 0.4));
                Box(x + 1, h - 4, radius + 10, 1, Mix(colors.Light, colors.Mist, 0.4));
            }
        }

        private void Cloud(double fraction, int h, int span, int tall)
        {
            // Anvil bases narrow to wisps. Colour is washed into the local sky.
            int center = XAt(fraction);
            int left = center - span / 2, right = left + span;
            for (int j = 0; j < tall; j++)
            {
                for (int x = left; x <= right; x++)
                    Dot(x, h + j, Mix(canvas.Get(x, SceneHeight - h - j), colors.Light, 0.23 - 0.045 * j));
                left += RandomInt(2, Math.Max(3, span / 6));
                right -= RandomInt(3, Math.Max(4, span / 5));
            }
            for (int x = center + span / 2 + 3; x < center + span / 2 + 10; x++)
                Dot(x, h, Mix(canvas.Get(x, SceneHeight - h), colors.Light, 0.16));
        }

        private void Birds(double fraction, int h)
        {
            int x = XAt(fraction);
            uint color = Rgba.Fade(colors.Front, 0.90);
            Box(x - 2, h + 1, 2, 1, color);
            Dot(x, h, color);
            Box(x + 1, h + 1, 2, 1, color);
            Dot(x + 7, h + 3, color);
            Dot(x + 8, h + 2, color);
            Dot(x + 9, h + 3, color);
            Dot(x - 7, h - 1, color);
            Dot(x - 6, h - 2, color);
            Dot(x - 5, h - 1, color);
        }

        // Control points span the entire monitor. Return the surface heights for trees and snow.
        private int[] Ridge(uint color, double grain, params (double pos, int height)[] shape)
        {
            var levels = new int[canvas.Width];
            int index = 1;
            double noise = 0;
            for (int i = 0; i < canvas.Width; i++)
            {
                while (index < shape.Length - 1 && i > XAt(shape[index].pos))
                    index++;
                var a = shape[index - 1];
                var b = shape[index];
                double t = (i - XAt(a.pos)) / (double)Math.Max(1, XAt(b.pos) - XAt(a.pos));
                noise = noise * 0.82 + (random.NextDouble() - 0.5) * grain;
                int height = Round(a.height * (1 - t) + b.height * t + noise);
                levels[i] = height;
                Box(i, height, 1, height, color);
            }
            return levels;
        }

        private void StillWater(int h, double fraction)
        {
            for (int j = 0; j < h; j++)
                Box(0, h - j, canvas.Width, 1, Mix(colors.SunSide, colors.Mid, 0.3 + 0.45 * j / h));
            int x = XAt(fraction);
            for (int i = 0; i < h; i++)
            {
                int size = RandomInt(3, 10) + i;
                Box(x - size / 2 + RandomInt(-3, 4), h - i, size, 1, Mix(colors.SunSide, colors.Light, 0.56 - 0.05 * i));
            }
            for (int i = 0; i < canvas.Width / 25; i++)
            {
                int spot = RandomInt(0, canvas.Width);
                Box(spot, RandomInt(1, h), RandomInt(2, 11), 1, Mix(colors.SunSide, colors.Gleam, 0.25));
            }
        }

        private void Fir(int x, int b, int height, uint ink)
        {
            Box(x, b + height, 1, height, ink);
            for (int y = 2; y < height; y++)
            {
                int r = Math.Max(1, (int)(y * 0.48 - (y % 3 == 0 ? 0.9 : 0)));
                Box(x - r, b + height - y, 2 * r + 1, 1, ink);
            }
        }

        private void Wood(int[] ridge, double start, double end, int maxHeight, uint color)
        {
            int limit = Math.Min(XAt(end), canvas.Width);
            for (int x = XAt(start); x < limit; x += RandomInt(3, 7))
                Fir(x, ridge[x] - 1, RandomInt(4, maxHeight), color);
        }

        private void Haze(double fraction, int h, int width)
        {
            int x = XAt(fraction);
            for (int i = -width; i <= width; i++)
                for (int y = 0; y <= 3; y++)
                {
                    int u = x + i, v = h - y;
                    Dot(u, v, Mix(canvas.Get(u, SceneHeight - v), colors.Mist, 0.42 * (1 - Math.Abs(i) / (double)width) * (1 - y * 0.24)));
                }
        }

        private void Savannah()
        {
            Sun(0.63, 14, 7);
            Cloud(0.12, 19, 52, 3);
            Cloud(0.53, 16, 35, 2);
            Cloud(0.85, 22, 48, 3);
            Ridge(colors.Far, 0.62, (0, 11), (0.078, 7), (0.134, 9), (0.186, 8), (0.214, 12),
                (0.252, 12), (0.273, 18), (0.305, 19), (0.313, 16), (0.324, 16),
                (0.342, 11), (0.364, 10), (0.44, 6), (0.47, 8), (0.61, 4),
                (0.68, 7), (0.72, 7), (0.764, 13), (0.792, 13), (0.8, 11),
                (0.842, 10), (0.904, 6), (1, 11));
            void Bluff(double fraction, int b, int r)
            {
                int x = XAt(fraction);
                for (int i = 0; i <= b; i++)
                {
                    int width = r + (i > 3 ? 2 : 0) + (i > 7 ? 2 : 0) + (i > b * 0.5 ? Round((i - b * 0.5) * 2.4) : 0);
                    Box(x - width, b - i, 2 * width, 1, colors.Mid);
                    int a = x < XAt(0.63) ? x + width : x - width;
                    Box(a - (x < XAt(0.63) ? 4 : 0), b - i, 4, 1, colors.SunSide);
                }
                Box(x - r - 1, b, 2 * r + 2, 1, Mix(colors.Mid, colors.SunSide, 0.4));
            }
            Bluff(0.203, 15, 7);
            Bluff(0.24, 12, 4);
            Bluff(0.861, 17, 10);
            Bluff(0.895, 12, 3);
            Haze(0.235, 7, 48);
            Haze(0.85, 6, 85);
            Ridge(Mix(colors.Far, colors.Mid, 0.5), 0.6, (0, 8), (0.095, 4), (0.17, 7), (0.3, 5), (0.427, 9),
                (0.492, 5), (0.61, 3), (0.81, 6), (0.949, 4), (1, 6));
            var roll = Ridge(colors.Front, 0.34, (0, 4), (0.08, 2), (0.21, 3), (0.34, 2), (0.407, 5),
                (0.52, 2), (0.64, 1), (0.738, 4), (0.82, 3), (0.946, 2),
                (1, 5));
            void Acacia(double fraction, int h)
            {
                int x = XAt(fraction), b = roll[x];
                Box(x, b + h - 3, 1, h - 2, colors.Front);
                Box(x + 1, b + 3, 1, 4, colors.Front);
                for (int i = 1; i <= h / 3; i++)
                {
                    Dot(x - i, b + h - 5 + i, colors.Front);
                    Dot(x + i, b + h - 6 + i, colors.Front);
                }
                for (int i = 0; i < 3; i++)
                {
                    int center = x + (i - 1) * h / 2, rad = (i == 1 ? 4 : 3) * h / 9;
                    int top = b + h - (i == 1 ? 0 : i + 1);
                    Box(center - rad, top, rad * 2 + 1, 2, colors.Front);
                    Box(center - rad + 2, top + 1, rad * 2 - 3, 1, colors.Front);
                }
            }
            Acacia(0.121, 8);
            Acacia(0.39, 11);
            Acacia(0.418, 7);
            Acacia(0.735, 13);
            Acacia(0.953, 8);
            Birds(0.544, 19);
        }

        private void Alpine()
        {
            Glow(XAt(0.43), 11, 74, colors.Light, 0.56);
            Cloud(0.375, 17, 28, 2);
            Cloud(0.14, 18, 55, 3);
            Cloud(0.55, 15, 47, 2);
            Cloud(0.89, 20, 43, 2);
            var peaks = Ridge(colors.Far, 1.12, (0, 7), (0.09, 12), (0.127, 10), (0.166, 16), (0.18, 14),
                (0.237, 23), (0.247, 20), (0.263, 19), (0.31, 10), (0.35, 13),
                (0.46, 5), (0.54, 12), (0.576, 10), (0.634, 17), (0.652, 15),
                (0.714, 26), (0.733, 21), (0.75, 20), (0.798, 11), (0.86, 15),
                (0.912, 7), (1, 10));
            foreach (var (fraction, radius) in new[] { (0.166, 10), (0.237, 24), (0.634, 13), (0.714, 32), (0.86, 13) })
            {
                int center = XAt(fraction);
                for (int i = -radius; i <= radius; i++)
                {
                    int x = center + i, top = peaks[x];
                    int depth = Round((radius - Math.Abs(i)) * 0.32) + RandomInt(-1, 1);
                    if (i < 0)
                        Box(x, top, 1, depth + 2, colors.SunSide);
                    if (top >= peaks[center] - 4 && depth > 0)
                    {
                        Box(x, top, 1, Math.Max(1, depth / 2 + RandomInt(-1, 1)), i < 0 ? colors.Light : colors.Gleam);
                    }
                }
            }
            Haze(0.294, 11, 58);
            Haze(0.647, 10, 89);
            var hill = Ridge(colors.Mid, 0.76, (0, 12), (0.08, 8), (0.148, 11), (0.218, 5), (0.285, 8),
                (0.398, 4), (0.45, 4), (0.606, 9), (0.66, 6), (0.808, 11),
                (0.873, 6), (0.954, 11), (1, 9));
            Wood(hill, 0.04, 0.115, 6, colors.Mid);
            Wood(hill, 0.555, 0.61, 5, colors.Mid);
            Wood(hill, 0.78, 0.844, 6, colors.Mid);
            StillWater(5, 0.43);
            var shore = Ridge(colors.Front, 0.37, (0, 4), (0.08, 2), (0.15, 4), (0.22, 1), (0.308, 3),
                (0.387, 0), (0.53, 0), (0.62, 3), (0.67, 1), (0.755, 2),
                (0.825, 4), (0.915, 2), (1, 4));
            Wood(shore, 0.0, 0.03, 8, colors.Front);
            Wood(shore, 0.13, 0.177, 7, colors.Front);
            Wood(shore, 0.275, 0.32, 8, colors.Front);
            Wood(shore, 0.6, 0.635, 7, colors.Front);
            Wood(shore, 0.798, 0.853, 10, colors.Front);
            Wood(shore, 0.97, 1, 9, colors.Front);
            Birds(0.496, 18);
        }

        private void Bronze()
        {
            Sun(0.385, 14, 7);
            Cloud(0.19, 21, 45, 2);
            Cloud(0.58, 15, 63, 3);
            Cloud(0.88, 17, 32, 2);
            Ridge(colors.Far, 0.58, (0, 12), (0.086, 7), (0.163, 11), (0.212, 10), (0.33, 5),
                (0.434, 8), (0.503, 5), (0.628, 13), (0.71, 8), (0.813, 6),
                (0.9, 11), (1, 6));
            void Temple(double fraction, int h, int levels, uint brick)
            {
                int x = XAt(fraction);
                for (int j = 0; j < levels; j++)
                {
                    int r = 6 + j * 4, top = h - 3 * j;
                    Box(x - r, top, r * 2, top, brick);
                    Box(x - r, top, r * 2, 1, Mix(brick, colors.Gleam, 0.42));
                    Box(x + r / 2, top - 1, (r + 1) / 2, 2, Mix(brick, colors.Front, 0.42));
                }
                Box(x - 2, h, 4, Math.Max(1, h - 5), Mix(brick, colors.SunSide, 0.57));
                Box(x - 4, h + 4, 8, 4, brick);
                Box(x - 5, h + 5, 10, 1, colors.Gleam);
                Box(x - 3, h + 3, 1, 2, colors.Light);
                Box(x, h + 3, 1, 2, colors.Light);
            }
            Temple(0.764, 12, 3, colors.Far);
            Temple(0.703, 18, 4, colors.Mid);
            Haze(0.74, 7, 72);
            Ridge(colors.Mid, 0.45, (0, 5), (0.1, 8), (0.186, 7), (0.31, 4), (0.365, 4),
                (0.415, 6), (0.51, 5), (0.61, 7), (0.68, 5), (0.81, 6),
                (0.903, 8), (1, 5));
            int gate = XAt(0.18);
            for (int i = 0; i < 6; i++)
            {
                Box(gate + i * 5, 13, 2, 7, colors.Mid);
                Box(gate + i * 5 - 1, 14, 4, 1, colors.Mid);
            }
            Box(gate - 1, 15, 19, 1, colors.SunSide);
            StillWater(5, 0.385);
            var sand = Ridge(colors.Front, 0.31, (0, 2), (0.061, 4), (0.126, 2), (0.224, 1), (0.308, 0),
                (0.411, 0), (0.5, 3), (0.68, 1), (0.8, 3), (0.92, 2),
                (1, 4));
            void Palm(double fraction, int h, int dir)
            {
                int x = XAt(fraction), b = sand[x];
                for (int j = 1; j <= h; j++)
                    Box(x + dir * (j * j / (h * 4)), b + j, 1, 1, colors.Front);
                x += dir * (h / 4);
                for (int i = -5; i <= 5; i++)
                {
                    Dot(x + i, b + h + 1 - i * i / 8, colors.Front);
                    if (Math.Abs(i) < 4)
                        Dot(x + i, b + h - i * i / 4, colors.Front);
                }
                Dot(x + 2, b + h + 2, colors.Front);
                Dot(x - 1, b + h + 2, colors.Front);
            }
            Palm(0.065, 10, -1);
            Palm(0.09, 7, 1);
            Palm(0.496, 9, -1);
            Palm(0.835, 11, 1);
            Palm(0.865, 8, -1);
            Birds(0.445, 18);
        }

        private void MiddleAges()
        {
            int moon = XAt(0.573);
            Glow(moon, 19, 54, colors.Gleam, 0.52);
            for (int i = -6; i <= 6; i++)
                for (int j = -6; j <= 6; j++)
                    if (i * i + j * j <= 40 && (i - 3) * (i - 3) + (j - 2) * (j - 2) > 30)
                        Dot(moon + i, 19 + j, 0xBFFFF1C5);
            Cloud(0.29, 20, 46, 3);
            Cloud(0.63, 17, 40, 2);
            Cloud(0.92, 23, 30, 2);
            Ridge(colors.Far, 0.8, (0, 10), (0.15, 17), (0.184, 13), (0.295, 9), (0.34, 13),
                (0.38, 11), (0.455, 15), (0.57, 6), (0.647, 7), (0.72, 11),
                (0.778, 9), (0.879, 17), (1, 9));
            var hills = Ridge(Mix(colors.Mid, colors.Far, 0.46), 0.63, (0, 7), (0.055, 10), (0.2, 6), (0.27, 9), (0.447, 5),
                (0.578, 3), (0.685, 8), (0.83, 6), (0.926, 10), (1, 6));
            Wood(hills, 0.01, 0.081, 5, colors.Mid);
            Wood(hills, 0.24, 0.311, 5, colors.Mid);
            Wood(hills, 0.855, 0.951, 6, colors.Mid);
            Haze(0.32, 8, 65);
            Haze(0.835, 10, 70);
            int x = XAt(0.716);
            void Spire(int dx, int h, int radius, int tip, bool banner)
            {
                int n = x + dx;
                Box(n - radius, h, 2 * radius + 1, h - 5, colors.Mid);
                Box(n - radius, h, 2, h - 6, Mix(colors.Mid, colors.SunSide, 0.45));
                Box(n - radius - 1, h, 2 * radius + 3, 1, Mix(colors.Mid, colors.Front, 0.35));
                for (int i = 0; i < tip; i++)
                {
                    int half = (tip - i) * radius / tip;
                    Box(n - half, h + i + 1, 1 + half * 2, 1, Mix(colors.Mid, colors.Front, 0.36));
                }
                if (banner)
                {
                    Box(n, h + tip + 4, 1, 4, colors.Mid);
                    Box(n + 1, h + tip + 4, 5, 2, 0xA8ED9965);
                    Dot(n + 6, h + tip + 4, 0xA8ED9965);
                }
                Box(n, h - 2, 1, 2, colors.Light);
            }
            Box(x - 18, 12, 39, 10, colors.Mid);
            for (int i = 0; i < 10; i++)
                Box(x - 18 + 4 * i, 13, 2, 1, colors.Mid);
            Spire(-15, 15, 2, 4, false);
            Spire(2, 19, 4, 6, true);
            Spire(13, 16, 2, 6, false);
            Spire(-6, 16, 3, 4, false);
            Spire(20, 13, 2, 3, false);
            for (int i = -15; i < 22; i += 5)
                Box(x + i, 10, 1, 2, colors.Light);
            // Low stone bridge over the valley.
            Arcade(XAt(0.366), XAt(0.504), 10, 4, Mix(colors.Mid, colors.Front, 0.65));
            Ridge(colors.Mid, 0.48, (0, 4), (0.1, 6), (0.22, 4), (0.354, 7), (0.403, 3),
                (0.464, 2), (0.513, 7), (0.595, 3), (0.703, 9), (0.761, 7),
                (0.834, 3), (1, 7));
            var trees = Ridge(colors.Front, 0.39, (0, 4), (0.12, 2), (0.191, 4), (0.29, 2), (0.324, 3),
                (0.425, 1), (0.543, 2), (0.65, 4), (0.761, 2), (0.873, 4),
                (1, 2));
            Wood(trees, 0.0, 0.06, 8, colors.Front);
            Wood(trees, 0.17, 0.224, 8, colors.Front);
            Wood(trees, 0.313, 0.343, 6, colors.Front);
            Wood(trees, 0.618, 0.656, 7, colors.Front);
            Wood(trees, 0.818, 0.899, 9, colors.Front);
            Wood(trees, 0.954, 0.98, 5, colors.Front);
            Birds(0.507, 17);
        }

        private void Arcade(int l, int r, int h, int count, uint ink)
        {
            Box(l, h, r - l, 2, ink);
            for (int i = 0; i <= count; i++)
            {
                int x = l + Round((r - l) * i / (double)count);
                Box(x - 1, h, 3, h, ink);
                Box(x - 2, h - 2, 5, 2, ink);
                Box(x - 4, h - 2, 9, 1, ink);
            }
        }

        private void Mill()
        {
            Glow(XAt(0.54), 8, 82, colors.Light, 0.62);
            Cloud(0.123, 16, 43, 2);
            Cloud(0.47, 17, 50, 2);
            Cloud(0.88, 19, 36, 2);
            Ridge(colors.Far, 0.65, (0, 6), (0.14, 11), (0.23, 7), (0.316, 11), (0.408, 5),
                (0.56, 4), (0.62, 5), (0.741, 9), (0.849, 5), (0.934, 10),
                (1, 6));
            void Stack(int x, int h, int width, int span)
            {
                Box(x, h, width, h, colors.Mid);
                Box(x - 1, h, width + 2, 1, colors.Mid);
                Box(x, h - 3, 1, h - 5, colors.SunSide);
                Box(x, h - 3, width, 1, Mix(colors.SunSide, colors.Mid, 0.45));
                for (int i = 0; i < span; i++)
                {
                    int top = Round(h + 2 + Math.Sqrt(i) * 1.1 + 0.62 * Math.Sin(i * 0.17));
                    int range = 1 + Math.Min(4, i / 5);
                    for (int j = 0; j < range; j++)
                    {
                        uint sky = canvas.Get(x + i + 1, SceneHeight - top + j);
                        Dot(x + i + 1, top - j, Mix(sky, colors.Mid, 0.55 * (1.0 - i / (double)span)));
                    }
                }
            }
            int plant = XAt(0.716);
            Stack(plant - 16, 16, 3, 27);
            Stack(plant - 5, 21, 4, 56);
            Stack(plant + 9, 14, 3, 22);
            for (int i = -4; i < 4; i++)
            {
                int x = plant + i * 9;
                for (int j = 0; j < 9; j++)
                    Box(x + j, 8 + j / 3, 1, 8 + j / 3, colors.Mid);
                Box(x + 3, 7, 4, 1, colors.Gleam);
            }
            int tank = XAt(0.192);
            Box(tank - 4, 12, 1, 10, colors.Mid);
            Box(tank + 4, 12, 1, 10, colors.Mid);
            Box(tank - 5, 16, 11, 6, colors.Mid);
            Box(tank - 6, 16, 13, 1, colors.Front);
            Box(tank - 3, 17, 7, 1, colors.Mid);
            Box(tank + 2, 14, 2, 3, colors.SunSide);
            Haze(0.746, 6, 80);
            Arcade(XAt(0.25), XAt(0.445), 9, Math.Clamp(canvas.Width / 78, 5, 11), colors.Mid);
            int wagon = XAt(0.31);
            Box(wagon, 12, 10, 3, colors.Mid);
            Box(wagon + 6, 14, 4, 2, colors.Mid);
            Box(wagon + 1, 14, 2, 3, colors.Mid);
            Box(wagon + 7, 13, 1, 1, colors.Light);
            Box(wagon + 11, 12, 9, 3, colors.Mid);
            Box(wagon + 21, 12, 8, 3, colors.Mid);
            Ridge(colors.Front, 0.42, (0, 3), (0.14, 5), (0.25, 3), (0.33, 1), (0.38, 2),
                (0.46, 5), (0.547, 2), (0.67, 4), (0.70, 2), (0.80, 4),
                (0.898, 3), (1, 4));
            foreach (double fraction in new[] { 0.06, 0.11, 0.931, 0.892 })
            {
                int x = XAt(fraction);
                Box(x - 6, 7, 12, 6, colors.Front);
                Box(x - 5, 8, 9, 1, colors.Front);
                Box(x - 4, 6, 2, 1, colors.Gleam);
                Dot(x + 2, 6, colors.Gleam);
            }
        }

        private void Skyline(double a, double b, int height, uint ink, bool windows)
        {
            for (int x = XAt(a); x < XAt(b);)
            {
                int span = RandomInt(4, 11);
                double k = (x - XAt(a)) / (double)(XAt(b) - XAt(a));
                int top = Round(3 + (height - 3) * Math.Sin(k * Math.PI) * (0.43 + random.NextDouble() * 0.57)) + RandomInt(0, 3);
                Box(x, top, span, top, ink);
                if (RandomInt(1, 3) == 2)
                    Box(x + 1, top + 1, span - 3, 1, ink);
                if (windows && top > 8)
                {
                    Box(x, top, 2, top - 3, Mix(ink, colors.SunSide, 0.47));
                    for (int y = top - 2; y > 5; y -= 3)
                        if (RandomInt(0, 4) > 2)
                            Box(x + 2, y, RandomInt(1, span - 2), 1, RandomInt(0, 2) > 0 ? colors.Gleam : colors.Light);
                }
                x += span + RandomInt(0, 3);
            }
        }

        private void Bay()
        {
            Sun(0.518, 14, 6, true);
            Cloud(0.26, 17, 42, 2);
            Cloud(0.627, 16, 50, 3);
            Cloud(0.861, 20, 44, 2);
            Ridge(colors.Far, 0.35, (0, 8), (0.152, 10), (0.29, 5), (0.45, 3), (0.539, 6),
                (0.698, 7), (0.834, 6), (0.969, 9), (1, 8));
            Skyline(0.0, 0.255, 15, colors.Far, false);
            Skyline(0.54, 0.88, 16, colors.Far, false);
            Skyline(0.895, 1, 11, colors.Far, false);
            Skyline(0.066, 0.215, 15, colors.Mid, true);
            Skyline(0.609, 0.805, 19, colors.Mid, true);
            Skyline(0.932, 1, 11, colors.Mid, false);
            int x = XAt(0.722);
            Box(x - 5, 21, 10, 18, colors.Mid);
            Box(x - 3, 24, 6, 4, colors.Mid);
            Box(x, 27, 1, 5, colors.Mid);
            Dot(x, 27, colors.Light);
            Box(x - 3, 24, 2, 19, Mix(colors.Mid, colors.Gleam, 0.35));
            for (int i = 0; i < 4; i++)
                Box(x + 1, 20 - i * 3, 3, 1, colors.Gleam);
            // A single span with sagging main cables.
            int l = XAt(0.283), r = XAt(0.405), middle = (l + r) / 2;
            for (int j = l - (r - l) / 2; j <= r + (r - l) / 2; j++)
            {
                double t = (j - middle) * 2.0 / (r - l);
                int h = Round(Math.Abs(t) <= 1 ? 9 + 7 * t * t : 16 - (Math.Abs(t) - 1) * 10);
                if ((j - l) % 7 == 0)
                    Box(j, h, 1, h - 6, colors.Mid);
                Dot(j, h, colors.Mid);
            }
            Box(XAt(0.207), 7, XAt(0.493) - XAt(0.207), 2, colors.Mid);
            foreach (int tower in new[] { l, r })
            {
                Box(tower - 1, 18, 3, 18, colors.Mid);
                Box(tower - 1, 17, 1, 11, Mix(colors.Mid, colors.Gleam, 0.52));
                Dot(tower, 18, colors.Light);
            }
            StillWater(5, 0.518);
            foreach (int at in new[] { x - 15, x + 5, x + 10, x + 19, XAt(0.16), XAt(0.117), l, r })
            {
                Box(at, 5, 2, 3, colors.Mid);
                Box(at + 1, 4, 3, 1, colors.Gleam);
            }
            Ridge(colors.Front, 0.27, (0, 4), (0.098, 2), (0.18, 3), (0.22, 1), (0.328, 0),
                (0.53, 0), (0.615, 2), (0.7, 1), (0.79, 2), (0.91, 1),
                (1, 4));
        }

        private void Tomorrow()
        {
            int planet = XAt(0.56);
            Glow(planet, 19, 55, colors.Gleam, 0.5);
            Disk(planet, 19, 9, 0xAF95F6FE, 0x9F8D72D5);
            for (int i = -22; i <= 22; i++)
            {
                double t = i / 22.0;
                int h = 19 + Round(t * 6), d = Round(3 * Math.Sqrt(1 - t * t));
                if (Math.Abs(i) > 8)
                    Dot(planet + i, h + d, colors.Gleam);
                Dot(planet + i, h - d, colors.Light);
            }
            for (int i = 0; i < 17; i++)
            {
                int x = RandomInt(0, canvas.Width), h = RandomInt(15, 28);
                if (Math.Abs(x - planet) > 35)
                    Dot(x, h, colors.Gleam);
            }
            foreach (double fraction in new[] { 0.123, 0.477, 0.876 })
            {
                int x = XAt(fraction), h = RandomInt(17, 24);
                Box(x - 1, h, 3, 1, colors.Gleam);
                Box(x, h + 1, 1, 3, colors.Light);
            }
            Ridge(colors.Far, 0.65, (0, 10), (0.08, 7), (0.197, 11), (0.278, 5), (0.39, 7),
                (0.47, 4), (0.538, 10), (0.631, 7), (0.68, 12), (0.755, 6),
                (0.857, 8), (0.94, 13), (1, 7));
            Skyline(0.077, 0.202, 12, colors.Mid, false);
            Skyline(0.57, 0.807, 14, colors.Mid, false);
            Skyline(0.83, 0.976, 10, colors.Mid, false);
            void Needle(double fraction, int h, int r, bool platform)
            {
                int x = XAt(fraction);
                for (int i = 0; i < h; i++)
                {
                    int radius = Round(r * Math.Pow((h - i) / (double)h, 2));
                    Box(x - radius, i + 1, 1 + radius * 2, 1, colors.Mid);
                    if (i > 5 && i < h - 1)
                        Dot(x - radius, i + 1, colors.Gleam);
                }
                Dot(x, h + 1, colors.Light);
                if (platform)
                {
                    Box(x - 6, h - 8, 13, 2, colors.Mid);
                    Box(x - 9, h - 7, 19, 1, colors.Mid);
                    Box(x - 11, h - 6, 23, 1, colors.Light);
                    Box(x - 4, h - 5, 9, 1, colors.Mid);
                    Glow(x, h - 6, 14, colors.Light, 0.28);
                }
            }
            Needle(0.149, 19, 7, true);
            Needle(0.662, 18, 9, false);
            Needle(0.719, 27, 9, true);
            Needle(0.769, 19, 6, false);
            Needle(0.92, 16, 5, false);
            int a = XAt(0.398), b = XAt(0.605);
            for (int x = a; x <= b; x++)
            {
                int h = Round(6.5 + 2.5 * Math.Sin(Math.PI * (x - a) / (b - a)));
                Box(x, h, 1, 2, colors.Mid);
                Dot(x, h + 1, colors.Gleam);
                if ((x - a) % (Math.Max(1, (b - a) / 4)) == 0)
                    Box(x, h, 2, h, colors.Mid);
            }
            Box(XAt(0.463), 12, 17, 2, colors.Mid);
            Box(XAt(0.463) + 2, 13, 12, 1, colors.Light);
            Box(XAt(0.463) + 17, 11, 2, 1, colors.Mid);
            Ridge(colors.Front, 0.44, (0, 4), (0.17, 3), (0.26, 1), (0.379, 3), (0.475, 2),
                (0.59, 4), (0.703, 2), (0.80, 5), (0.89, 3), (1, 4));
        }

        private void OldTown()
        {
            Glow(XAt(0.64), 10, 98, colors.Mist, 0.68);
            Cloud(0.237, 18, 45, 2);
            Cloud(0.739, 20, 40, 3);
            Cloud(0.82, 15, 24, 2);
            Ridge(colors.Far, 0.43, (0, 13), (0.08, 7), (0.11, 9), (0.21, 6), (0.36, 12),
                (0.45, 9), (0.565, 11), (0.671, 4), (0.8, 10), (0.918, 6),
                (1, 14));
            Skyline(0, 0.18, 12, colors.Mid, false);
            Skyline(0.24, 0.41, 14, colors.Mid, true);
            Skyline(0.705, 0.922, 13, colors.Mid, false);
            int x = XAt(0.795);
            Box(x - 4, 17, 9, 14, colors.Mid);
            Box(x - 5, 17, 11, 1, colors.Front);
            for (int i = 0; i < 5; i++)
                Box(x - 4 + i, 18 + i, 9 - i * 2, 1, colors.Mid);
            Box(x, 24, 1, 4, colors.Gleam);
            Box(x + 1, 24, 4, 2, colors.Light);
            Disk(x, 14, 2, colors.Light, colors.Light);
            Box(x, 15, 1, 2, colors.Front);
            Dot(x + 1, 14, colors.Front);
            Birds(0.542, 17);
            var trees = Ridge(colors.Front, 0.48, (0, 4), (0.157, 2), (0.247, 4), (0.335, 3), (0.52, 5),
                (0.65, 2), (0.755, 4), (0.861, 2), (0.965, 5), (1, 4));
            Wood(trees, 0.175, 0.24, 8, colors.Front);
            Wood(trees, 0.422, 0.468, 9, colors.Front);
            Wood(trees, 0.539, 0.565, 7, colors.Front);
            Wood(trees, 0.916, 0.964, 10, colors.Front);
        }
    }
}
