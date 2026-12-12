using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private sealed record LandscapePalette(uint Haze, uint Far, uint Middle, uint Near, uint Light);

    private static readonly LandscapePalette[] Landscapes =
    [
        new(0xFFB96C43, 0xFFD1976E, 0xFF9E5741, 0xFF624D42, 0xFFFFDA9A),
        new(0xFF61919D, 0xFF94B5CA, 0xFF5E8C9F, 0xFF375F5C, 0xFFD3EDF1),
        new(0xFFD1994D, 0xFFBCA876, 0xFFAD774E, 0xFF67754D, 0xFFFFDE95),
        new(0xFF638B79, 0xFF809A93, 0xFF6E7983, 0xFF425D54, 0xFFCFD6BB),
        new(0xFFBD8052, 0xFFB38A78, 0xFF836964, 0xFF525760, 0xFFF6B26B),
        new(0xFF658FB9, 0xFF86A9C1, 0xFF607EAF, 0xFF3C5570, 0xFFABDCE3),
        new(0xFF8574AF, 0xFF9A8EBE, 0xFF6B6ABA, 0xFF445481, 0xFF83F1DF)
    ];

    internal static void PaintWorldLandscape(PixelCanvas target, Era era, int ground)
    {
        const int repeat = 132;
        LandscapePalette palette = Landscapes[(int)era];
        var layer = new PixelCanvas(target.Width, ground);
        for (int y = 0; y < ground; y++)
        {
            double height = Math.Clamp((y - (ground - 30)) / 29.0, 0, 1);
            target.Fill(0, y, target.Width, 1, Rgba.Fade(palette.Haze, 0.14 * height * height));
        }

        for (int x = -8; x < target.Width; x += repeat)
            Far(x);
        Composite(0.23);
        layer.Clear();
        for (int x = -8; x < target.Width; x += repeat)
            Middle(x);
        Composite(0.37);
        layer.Clear();
        layer.Fill(0, ground - 3, target.Width, 3, palette.Near);
        for (int x = -8; x < target.Width; x += repeat)
            Near(x);
        Composite(0.51);

        void Composite(double opacity)
        {
            for (int i = 0; i < layer.Pixels.Length; i++)
                if (layer.Pixels[i] != 0)
                    target.Pixels[i] = Rgba.Over(Rgba.Fade(layer.Pixels[i], opacity), target.Pixels[i]);
        }

        void Far(int x)
        {
            switch (era)
            {
                case Era.Primitive:
                    layer.Fill(x + 91, ground - 24, 7, 7, palette.Light);
                    layer.Fill(x + 90, ground - 23, 9, 5, palette.Light);
                    Steps(x + 22, 17, 44, 4, palette.Far);
                    Steps(x + 108, 12, 33, 3, palette.Far);
                    break;
                case Era.Stone:
                    Peak(x + 32, 25, 30, palette.Far);
                    Peak(x + 64, 18, 21, palette.Far);
                    Peak(x + 111, 23, 28, palette.Far);
                    layer.Fill(x + 30, ground - 23, 5, 2, palette.Light);
                    layer.Fill(x + 109, ground - 21, 5, 2, palette.Light);
                    break;
                case Era.Bronze:
                    Peak(x + 24, 16, 38, palette.Far);
                    Peak(x + 89, 13, 42, palette.Far);
                    layer.Fill(x + 96, ground - 24, 7, 7, palette.Light);
                    break;
                case Era.Medieval:
                    Peak(x + 28, 17, 31, palette.Far);
                    Peak(x + 59, 21, 34, palette.Far);
                    Peak(x + 111, 15, 28, palette.Far);
                    break;
                case Era.Industrial:
                    layer.Fill(x + 16, ground - 25, 10, 3, palette.Far);
                    layer.Fill(x + 23, ground - 28, 16, 4, palette.Far);
                    layer.Fill(x + 38, ground - 29, 12, 3, palette.Far);
                    layer.Fill(x + 87, ground - 21, 20, 3, palette.Far);
                    layer.Fill(x + 101, ground - 23, 22, 3, palette.Far);
                    break;
                case Era.Modern:
                    for (int i = 0; i < 11; i++)
                    {
                        int height = 11 + i * 13 % 14;
                        layer.Fill(x + i * 12, ground - height, 8, height, palette.Far);
                    }
                    break;
                case Era.Future:
                    layer.Fill(x + 10, ground - 22, 40, 1, palette.Light);
                    layer.Fill(x + 19, ground - 24, 21, 1, palette.Light);
                    layer.Fill(x + 82, ground - 13, 31, 1, palette.Light);
                    layer.Set(x + 69, ground - 26, palette.Light);
                    layer.Set(x + 121, ground - 23, palette.Light);
                    break;
            }
        }

        void Middle(int x)
        {
            switch (era)
            {
                case Era.Primitive:
                    Steps(x + 50, 12, 42, 3, palette.Middle);
                    Steps(x + 120, 9, 46, 3, palette.Middle);
                    break;
                case Era.Stone:
                    Peak(x + 53, 14, 27, palette.Middle);
                    Peak(x + 95, 12, 23, palette.Middle);
                    break;
                case Era.Bronze:
                    Steps(x + 49, 21, 37, 5, palette.Middle);
                    Steps(x + 106, 13, 25, 3, palette.Middle);
                    layer.Fill(x + 46, ground - 23, 7, 3, palette.Light);
                    break;
                case Era.Medieval:
                    layer.Fill(x + 31, ground - 12, 45, 12, palette.Middle);
                    for (int i = 0; i < 4; i++)
                        layer.Fill(x + 39 + i * 8, ground - 14, 4, 2, palette.Middle);
                    Tower(x + 30, 18);
                    Tower(x + 70, 22);
                    break;
                case Era.Industrial:
                    layer.Fill(x + 10, ground - 11, 63, 11, palette.Middle);
                    for (int i = 0; i < 4; i++)
                        for (int rise = 0; rise < 5; rise++)
                            layer.Fill(x + 15 + i * 14 + rise * 2, ground - 11 - rise, 11 - rise * 2, rise + 1, palette.Middle);
                    Chimney(x + 12, 22);
                    Chimney(x + 79, 19);
                    Chimney(x + 89, 16);
                    layer.Fill(x + 76, ground - 10, 44, 10, palette.Middle);
                    break;
                case Era.Modern:
                    Tower(x + 36, 22);
                    Tower(x + 51, 27);
                    Tower(x + 104, 19);
                    layer.Fill(x + 58, ground - 30, 1, 4, palette.Middle);
                    for (int y = ground - 22; y < ground - 6; y += 3)
                        layer.Fill(x + 54, y, 5, 1, palette.Light);
                    break;
                case Era.Future:
                    Peak(x + 30, 22, 13, palette.Middle);
                    Peak(x + 108, 26, 16, palette.Middle);
                    layer.Fill(x + 66, ground - 19, 3, 14, palette.Middle);
                    layer.Fill(x + 54, ground - 20, 27, 1, palette.Light);
                    layer.Fill(x + 49, ground - 18, 37, 1, palette.Light);
                    layer.Fill(x + 54, ground - 16, 27, 1, palette.Light);
                    break;
            }
        }

        void Near(int x)
        {
            switch (era)
            {
                case Era.Primitive:
                    Acacia(x + 26, 9);
                    Acacia(x + 82, 7);
                    break;
                case Era.Stone:
                case Era.Medieval:
                    Peak(x + 12, 9, 4, palette.Near);
                    Peak(x + 21, 12, 5, palette.Near);
                    Peak(x + 85, 7, 4, palette.Near);
                    Peak(x + 94, 10, 5, palette.Near);
                    break;
                case Era.Bronze:
                    for (int i = 0; i < 7; i++)
                    {
                        int reed = x + (i < 4 ? 16 : 89) + i * 3;
                        int height = 4 + i * 5 % 4;
                        layer.Fill(reed, ground - height, 1, height, palette.Near);
                    }
                    layer.Fill(x + 24, ground - 4, 44, 1, palette.Light);
                    break;
                case Era.Industrial:
                    layer.Fill(x + 34, ground - 8, 60, 2, palette.Near);
                    layer.Fill(x + 38, ground - 7, 2, 7, palette.Near);
                    layer.Fill(x + 88, ground - 7, 2, 7, palette.Near);
                    layer.Fill(x + 73, ground - 7, 1, 4, palette.Near);
                    break;
                case Era.Modern:
                    layer.Fill(x + 3, ground - 6, 55, 2, palette.Near);
                    layer.Fill(x + 12, ground - 5, 2, 4, palette.Near);
                    layer.Fill(x + 49, ground - 5, 2, 4, palette.Near);
                    layer.Fill(x + 88, ground - 6, 35, 2, palette.Near);
                    layer.Fill(x + 108, ground - 5, 2, 4, palette.Near);
                    break;
                case Era.Future:
                    layer.Fill(x + 6, ground - 6, 40, 2, palette.Near);
                    layer.Fill(x + 80, ground - 6, 28, 2, palette.Near);
                    layer.Fill(x + 20, ground - 5, 2, 5, palette.Near);
                    layer.Fill(x + 94, ground - 5, 2, 5, palette.Near);
                    layer.Fill(x + 25, ground - 7, 12, 1, palette.Light);
                    layer.Fill(x + 87, ground - 7, 7, 1, palette.Light);
                    break;
            }
        }

        void Peak(int center, int height, int radius, uint color)
        {
            for (int i = 0; i < height; i++)
            {
                int half = i * radius / height;
                layer.Fill(center - half, ground - height + i, half * 2 + 1, 1, color);
            }
        }

        void Steps(int center, int height, int width, int tiers, uint color)
        {
            for (int i = 0; i < tiers; i++)
            {
                int plateau = width * (i + 2) / (tiers + 1);
                int top = ground - height + height * i / tiers;
                layer.Fill(center - plateau / 2, top, plateau, ground - top, color);
            }
        }

        void Tower(int x, int height)
        {
            layer.Fill(x, ground - height, 12, height, palette.Middle);
            layer.Fill(x - 1, ground - height - 1, 14, 1, palette.Middle);
        }

        void Chimney(int x, int height)
        {
            layer.Fill(x, ground - height, 3, height, palette.Middle);
            layer.Fill(x - 1, ground - height, 5, 2, palette.Middle);
        }

        void Acacia(int x, int height)
        {
            layer.Fill(x, ground - height, 1, height, palette.Near);
            layer.Fill(x - 5, ground - height, 10, 2, palette.Near);
            layer.Fill(x - 3, ground - height - 1, 7, 1, palette.Near);
        }
    }
}
