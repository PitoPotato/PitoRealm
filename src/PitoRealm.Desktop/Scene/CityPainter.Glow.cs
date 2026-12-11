namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private uint[] buildingGlow = [];

    private void ResetBuildingGlow()
    {
        if (buildingGlow.Length != canvas.Pixels.Length)
            buildingGlow = new uint[canvas.Pixels.Length];
        else
            Array.Clear(buildingGlow);
    }

    private static bool EmitsLight(uint lit, uint unlit) =>
        lit >> 24 != 0 && unlit >> 24 != 0 && Brightness(lit) - Brightness(unlit) >= 140;

    private static int Brightness(uint color) =>
        (int)(((color >> 16) & 255) + ((color >> 8) & 255) + (color & 255));

    private void StoreBuildingGlow(int x, int y, uint color)
    {
        const int radius = 5;
        for (int dy = -radius; dy <= radius; dy++)
        {
            int py = y + dy;
            if (py < 0 || py >= WorldGround + 2)
                continue;
            for (int dx = -radius; dx <= radius; dx++)
            {
                int px = x + dx;
                if ((uint)px >= (uint)canvas.Width || dx == 0 && dy == 0)
                    continue;
                int alpha = GlowOpacity(dx, dy, radius, 101);
                int index = py * canvas.Width + px;
                if (alpha > buildingGlow[index] >> 24)
                    buildingGlow[index] = (uint)alpha << 24 | (color & 0x00FFFFFF);
            }
        }
    }

    private void CompositeBuildingGlow()
    {
        for (int i = 0; i < buildingGlow.Length; i++)
        {
            if (buildingGlow[i] != 0)
                canvas.Pixels[i] = Rgba.Over(buildingGlow[i], canvas.Pixels[i]);
        }
    }

    private void Halo(int x, int y, uint color, int radius, int intensity)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            int py = y + dy;
            if (py < 1 || py >= 34)
                continue;
            for (int dx = -radius; dx <= radius; dx++)
            {
                int px = x + dx;
                int alpha = GlowOpacity(dx, dy, radius, intensity);
                if (alpha > 0)
                    canvas.Set(px, py, Rgba.Over((uint)alpha << 24 | (color & 0x00FFFFFF), canvas.Get(px, py)));
            }
        }
    }

    private static int GlowOpacity(int dx, int dy, int radius, int intensity)
    {
        int radiusSquared = radius * radius;
        int falloff = radiusSquared - dx * dx - dy * dy;
        return falloff <= 0 ? 0 : intensity * falloff * falloff / (radiusSquared * radiusSquared);
    }
}
