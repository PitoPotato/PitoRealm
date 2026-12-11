using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private const uint Fracture = 0xFF2C262B;
    private const uint BrokenEdge = 0xFFC39579;

    /// <summary>Applies a structural variant to the isolated texture without changing its original footprint.</summary>
    private static void DrawStructuralTexture(PixelCanvas art, int width, int top, int bottom,
        Condition condition, uint seed, uint wall)
    {
        if (condition == Condition.Intact)
            return;

        int height = bottom - top + 1;
        bool fromRight = (seed & 1) == 0;
        switch (condition)
        {
            case Condition.Damaged:
                Crack(art, 0, top, width, bottom, seed);
                // The lightest damage keeps the roofline and introduces a small fracture on the facade.
                BreakMasonry(art, width, top + height / 3, bottom, fromRight, seed);
                break;

            case Condition.Severe:
                for (int x = 0; x < width; x++)
                {
                    int column = fromRight ? width - 1 - x : x;
                    int removed = Math.Max(2, height / 2 - x * height / Math.Max(2, width));
                    if (x * 2 < width)
                        Shear(art, column, top, top + removed + (int)(Mix(seed, x) % 2), bottom);
                }
                art.Transform(0, top, width, height, pixel => Rgba.Shade(pixel, 0.86));
                BreakMasonry(art, width, top + height / 3, bottom, !fromRight, seed);
                ScatterRubble(art, width, bottom, seed, wall, maximumHeight: 2);
                break;

            case Condition.Critical:
                for (int x = 0; x < width; x++)
                {
                    int column = fromRight ? width - 1 - x : x;
                    int shell = x < width / 2 ? Math.Max(2, height / 4) : Math.Max(3, height / 2);
                    shell += (int)(Mix(seed, x + 41) % 2);
                    Shear(art, column, top, bottom - shell + 1, bottom);
                }
                art.Transform(0, top, width, height, pixel => Rgba.Shade(pixel, 0.7));
                BreakMasonry(art, width, bottom - height / 3, bottom, fromRight, seed);
                ScatterRubble(art, width, bottom, seed, wall, maximumHeight: 3);
                break;

            case Condition.Ruined:
                art.Clear();
                // A low pile with gaps along the former walls gives the wreck no standing facade.
                ScatterRubble(art, width, bottom, seed, wall, maximumHeight: Math.Clamp(height / 6, 2, 5), collapsed: true);
                break;
        }
    }

    private static void Shear(PixelCanvas art, int column, int top, int cut, int bottom)
    {
        art.Fill(column, top, 1, cut - top, 0);
        for (int y = cut; y < bottom; y++)
        {
            if (art.Get(column, y) == 0)
                continue;
            art.Set(column, y, BrokenEdge);
            if (art.Get(column, y + 1) != 0)
                art.Set(column, y + 1, Fracture);
            break;
        }
    }

    private static void BreakMasonry(PixelCanvas art, int width, int top, int bottom, bool fromRight, uint seed)
    {
        int side = fromRight ? -1 : 1;
        int x = fromRight ? width - Math.Max(2, width / 5) : Math.Max(1, width / 5);
        for (int y = top; y < bottom; y++)
        {
            if (art.Get(x, y) != 0)
                art.Set(x, y, Fracture);
            if ((Mix(seed, y) & 1) == 0)
                x = Math.Clamp(x + side, 0, width - 1);
        }
    }

    private static void ScatterRubble(PixelCanvas art, int width, int bottom, uint seed, uint wall,
        int maximumHeight, bool collapsed = false)
    {
        for (int x = 0; x < width; x++)
        {
            uint stone = Mix(seed, x + 153);
            if (collapsed ? x > 0 && x < width - 1 && stone % 5 == 0 : stone % 3 != 0)
                continue;
            int pile = 1 + (int)(stone % (uint)maximumHeight);
            for (int level = 0; level < pile; level++)
            {
                uint color = (stone + (uint)level) % 3 == 0 ? 0xFF72696A : Rgba.Shade(wall, level == pile - 1 ? 0.7 : 0.47);
                art.Set(x, bottom - level, color);
            }
        }
    }

    private static void DrawFacadeLight(PixelCanvas art, int width, int top, int bottom, bool power)
    {
        // Reveal a surviving low window or utility light independently of the structural texture.
        uint lamp = power ? 0xFFFFD58E : 0xFF2A3544;
        int fallbackX = -1;
        int fallbackY = bottom;
        for (int y = bottom; y >= top; y--)
        {
            for (int x = 0; x < width; x++)
            {
                uint pixel = art.Get(x, y);
                if (pixel == 0)
                    continue;
                if (fallbackX < 0)
                {
                    fallbackX = x;
                    fallbackY = y;
                }
                if (y > bottom - 2 || x < Math.Max(1, width / 5) || x >= width - 1 ||
                    pixel is Fracture or BrokenEdge || art.Get(x + 1, y) == 0)
                    continue;
                art.Set(x, y, lamp);
                return;
            }
        }
        if (fallbackX >= 0)
            art.Set(fallbackX, fallbackY, lamp);
    }
}
