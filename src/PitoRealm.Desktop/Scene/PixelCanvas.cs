namespace PitoRealm.Desktop.Scene;

/// <summary>A small 32-bit ARGB pixel buffer (0xAARRGGBB, not premultiplied).</summary>
internal sealed class PixelCanvas(int width, int height)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    public uint[] Pixels { get; } = new uint[width * height];

    public void Clear() => Array.Clear(Pixels);

    public void Set(int x, int y, uint color)
    {
        if ((uint)x < (uint)Width && (uint)y < (uint)Height)
            Pixels[y * Width + x] = color;
    }

    public uint Get(int x, int y) =>
        (uint)x < (uint)Width && (uint)y < (uint)Height ? Pixels[y * Width + x] : 0;

    public void Fill(int x, int y, int width, int height, uint color)
    {
        for (int row = y; row < y + height; row++)
        {
            for (int column = x; column < x + width; column++)
                Set(column, row, color);
        }
    }

    public void Transform(int x, int y, int width, int height, Func<uint, uint> change)
    {
        for (int row = Math.Max(0, y); row < Math.Min(Height, y + height); row++)
        {
            for (int column = Math.Max(0, x); column < Math.Min(Width, x + width); column++)
            {
                int index = row * Width + column;
                if (Pixels[index] != 0)
                    Pixels[index] = change(Pixels[index]);
            }
        }
    }

    /// <summary>Puts a soft dark edge around solid shapes so they read on light and dark wallpapers.</summary>
    public void Outline(uint shade)
    {
        uint[] source = (uint[])Pixels.Clone();
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (source[y * Width + x] >> 24 != 0)
                    continue;
                if (Solid(source, x - 1, y) || Solid(source, x + 1, y) || Solid(source, x, y - 1) || Solid(source, x, y + 1))
                    Pixels[y * Width + x] = shade;
            }
        }
    }

    private bool Solid(uint[] source, int x, int y) =>
        (uint)x < (uint)Width && (uint)y < (uint)Height && source[y * Width + x] >> 24 >= 0xC0;

    /// <summary>Draws text in the strip's pixel font. Returns the width drawn.</summary>
    public int Text(int x, int y, string text, uint color)
    {
        int start = x;
        foreach (char character in text)
        {
            string[] glyph = Glyph(character);
            for (int row = 0; row < glyph.Length; row++)
            {
                for (int column = 0; column < glyph[row].Length; column++)
                {
                    if (glyph[row][column] == '#')
                        Set(x + column, y + row + 5 - glyph.Length, color);
                }
            }
            x += glyph[0].Length + 1;
        }
        return x - start - 1;
    }

    /// <summary>The width <see cref="Text"/> would draw.</summary>
    public static int TextWidth(string text)
    {
        int width = -1;
        foreach (char character in text)
            width += Glyph(character)[0].Length + 1;
        return width;
    }

    private static readonly string[] UnknownGlyph = ["...", "...", "...", "...", "..."];
    private static readonly string[][] Glyphs = Enumerable.Range(0, 128).Select(value => CreateGlyph((char)value)).ToArray();

    private static string[] Glyph(char character) => character < Glyphs.Length ? Glyphs[character] : UnknownGlyph;

    private static string[] CreateGlyph(char character) => character switch
    {
        '0' => ["###", "#.#", "#.#", "#.#", "###"],
        '1' => [".#.", "##.", ".#.", ".#.", "###"],
        '2' => ["###", "..#", "###", "#..", "###"],
        '3' => ["###", "..#", "###", "..#", "###"],
        '4' => ["#.#", "#.#", "###", "..#", "..#"],
        '5' => ["###", "#..", "###", "..#", "###"],
        '6' => ["###", "#..", "###", "#.#", "###"],
        '7' => ["###", "..#", ".#.", ".#.", ".#."],
        '8' => ["###", "#.#", "###", "#.#", "###"],
        '9' => ["###", "#.#", "###", "..#", "###"],
        'A' => [".#.", "#.#", "###", "#.#", "#.#"],
        'C' => ["###", "#..", "#..", "#..", "###"],
        'D' => ["##.", "#.#", "#.#", "#.#", "##."],
        'G' => ["###", "#..", "#.#", "#.#", "###"],
        'H' => ["#.#", "#.#", "###", "#.#", "#.#"],
        'I' => ["###", ".#.", ".#.", ".#.", "###"],
        'K' => ["#.#", "##.", "#..", "##.", "#.#"],
        'N' => ["#..#", "##.#", "#.##", "#..#", "#..#"],
        'P' => ["###", "#.#", "###", "#..", "#.."],
        'Q' => [".##.", "#..#", "#..#", "#.##", ".###"],
        'S' => ["###", "#..", "###", "..#", "###"],
        'T' => ["###", ".#.", ".#.", ".#.", ".#."],
        'U' => ["#.#", "#.#", "#.#", "#.#", "###"],
        'Y' => ["#.#", "#.#", ".#.", ".#.", ".#."],
        'O' => ["###", "#.#", "#.#", "#.#", "###"],
        'F' => ["###", "#..", "##.", "#..", "#.."],
        'L' => ["#..", "#..", "#..", "#..", "###"],
        'M' => ["#...#", "##.##", "#.#.#", "#...#", "#...#"],
        ':' => [".", "#", ".", "#", "."],
        '/' => ["..#", "..#", ".#.", "#..", "#.."],
        '<' => ["..#", ".#.", "#..", ".#.", "..#"],
        '!' => ["#", "#", "#", ".", "#"],
        '+' => ["...", ".#.", "###", ".#.", "..."],
        'W' => ["#...#", "#...#", "#.#.#", "#.#.#", ".#.#."],
        ' ' => ["..", "..", "..", "..", ".."],
        _ => UnknownGlyph
    };
}

internal static class Rgba
{
    public static uint Opaque(uint rgb) => 0xFF000000 | rgb;

    public static uint Shade(uint color, double factor)
    {
        uint Channel(int shift) => (uint)Math.Clamp((int)Math.Round(((color >> shift) & 0xFF) * factor), 0, 255);
        return (color & 0xFF000000) | (Channel(16) << 16) | (Channel(8) << 8) | Channel(0);
    }

    public static uint Fade(uint color, double factor) =>
        ((uint)Math.Round((color >> 24) * factor) << 24) | (color & 0x00FFFFFF);

    public static uint Premultiply(uint color)
    {
        uint alpha = color >> 24;
        if (alpha is 0 or 255)
            return alpha == 0 ? 0 : color;
        uint Channel(int shift) => (((color >> shift) & 0xFF) * alpha + 127) / 255;
        return (alpha << 24) | (Channel(16) << 16) | (Channel(8) << 8) | Channel(0);
    }

    public static uint Over(uint foreground, uint background)
    {
        uint alpha = foreground >> 24;
        if (alpha == 0)
            return background;
        if (alpha == 255)
            return foreground;

        uint frontWeight = alpha * 255;
        uint backWeight = (background >> 24) * (255 - alpha);
        uint combined = frontWeight + backWeight;
        uint Channel(int shift) => ((((foreground >> shift) & 0xFF) * frontWeight) +
                                   (((background >> shift) & 0xFF) * backWeight) + combined / 2) / combined;
        return (((combined + 127) / 255) << 24) | (Channel(16) << 16) | (Channel(8) << 8) | Channel(0);
    }
}
