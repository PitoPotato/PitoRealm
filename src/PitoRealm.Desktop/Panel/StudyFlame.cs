using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Desktop.Scene;

namespace PitoRealm.Desktop.Panel;

/// <summary>32-pixel study flames and the sleeping spirit, shared by both timers.</summary>
internal static class StudyFlame
{
    private const int Size = 32;
    private const int Stride = Size * sizeof(uint);
    private const string ResourcePrefix = "PitoRealm.Desktop.Assets.StudyFlame.";
    private const int Columns = 14;
    private const int StudyFrames = Columns * 6;
    private const int RestFrames = StudyFrames * 2;

    private sealed record Palette(string Sheet, string Name, uint Accent, uint Ink, int X, int Y, int Phase, int Direction);

    private static readonly Palette[] Palettes =
    [
        new("Yellow", "Golden", 0xFFEFD8A6, 0xFF42252C, 15, 25, 0, 1),
        new("Red", "Scarlet", 0xFFFFA493, 0xFF491D32, 16, 25, 21, -1),
        new("Purple", "Violet", 0xFFF3DAFF, 0xFF321B48, 16, 25, 55, 1),
        new("Blue", "Blue", 0xFFE0F3FF, 0xFF152144, 15, 24, 36, -1),
        new("Green", "Green", 0xFFD5FCEA, 0xFF193D31, 16, 25, 68, 1),
        new("White", "White", 0xFFF0EFFF, 0xFF363745, 15, 24, 12, -1)
    ];

    private static readonly Lazy<BitmapSource[]>[] Flames = Palettes
        .Select(palette => new Lazy<BitmapSource[]>(() => Load(palette.Sheet, palette))).ToArray();
    private static readonly Lazy<BitmapSource[]> Sleeping = new(() => Load("Rest", null));

    // Both loops last 8.4 seconds. Only the drifting Zs need the faster cadence.
    internal static TimeSpan FrameInterval(bool resting) => TimeSpan.FromMilliseconds(resting ? 50 : 100);

    internal static int StageFor(long milliseconds) => milliseconds switch
    {
        >= 360 * 60_000L => 5,
        >= 270 * 60_000L => 4,
        >= 180 * 60_000L => 3,
        >= 60 * 60_000L => 2,
        >= 30 * 60_000L => 1,
        _ => 0
    };

    internal static BitmapSource Image(int stage, int frame, bool resting) =>
        resting ? Sleeping.Value[frame] : Flames[stage].Value[frame];

    internal static int NextFrame(int frame, bool resting) =>
        (frame + 1) % (resting ? RestFrames : StudyFrames);

    internal static Brush ClockBrush(int stage, bool resting)
    {
        uint rgb = resting ? 0xFFD2D2D2 : Palettes[stage].Accent;
        var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        brush.Freeze();
        return brush;
    }

    internal static string MascotName(int stage, bool resting) =>
        resting ? "Sleeping flame on a cloud" : $"{Palettes[stage].Name} study flame";

    private static BitmapSource[] Load(string sheetName, Palette? face)
    {
        string resource = ResourcePrefix + sheetName + ".png";
        using Stream stream = typeof(StudyFlame).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidDataException($"Missing study flame sprite sheet: {resource}");
        BitmapSource sheet = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        int rows = face is null ? RestFrames / Columns : 1;
        if (sheet.PixelWidth != Columns * Size || sheet.PixelHeight != rows * Size)
            throw new InvalidDataException($"Unexpected dimensions for study flame sprite sheet: {resource}");

        var source = new FormatConvertedBitmap(sheet, PixelFormats.Bgra32, null, 0);
        var frames = new BitmapSource[face is null ? RestFrames : StudyFrames];
        var sprite = new PixelCanvas(Size, Size);
        for (int frame = 0; frame < frames.Length; frame++)
        {
            // Fire repeats every 14 ticks underneath a longer expression cycle.
            // The resting sheet already contains the complete animation, in row-major order.
            int column = frame % Columns;
            int row = face is null ? frame / Columns : 0;
            source.CopyPixels(new Int32Rect(column * Size, row * Size, Size, Size), sprite.Pixels, Stride, 0);
            if (face is not null)
                DrawFace(sprite, face, frame);

            var image = BitmapSource.Create(Size, Size, 96, 96, PixelFormats.Bgra32, null, sprite.Pixels, Stride);
            image.Freeze();
            frames[frame] = image;
        }
        return frames;
    }

    private static void DrawFace(PixelCanvas sprite, Palette face, int frame)
    {
        int tick = (frame + face.Phase) % StudyFrames;
        int glance = face.Direction * (tick is >= 10 and < 25 ? 1 : tick is >= 51 and < 65 ? -1 : 0);
        bool blink = tick is 29 or 30 or 74;
        bool narrow = tick is >= 8 and < 15 or >= 34 and < 42 or >= 59 and < 66;
        bool arched = tick is >= 16 and < 23 or >= 53 and < 62;
        bool smirk = tick is >= 13 and < 28 or >= 36 and < 44 or >= 52 and < 69;
        bool lift = tick is >= 17 and < 22 or >= 55 and < 61;
        bool lean = tick is >= 14 and < 25 or >= 53 and < 64;
        int cx = face.X + glance;
        int cy = face.Y - (lean ? 1 : 0);

        for (int side = -1; side <= 1; side += 2)
        {
            int x = cx + 4 * side;
            // These two sprites have higher, off-centre highlights.
            if (glance != 0 && face.Sheet is "Blue" or "White")
                x = side < 0 ? 12 : glance < 0 ? 18 : 19;
            int y = cy - (side == 1 && arched ? 1 : 0);

            // The upper edge stays angled even at the narrowest point of the blink.
            sprite.Set(x, y - (blink ? 1 : 2), face.Ink);
            if (!blink)
            {
                sprite.Set(x - side, y - 1, face.Ink);
                if (!narrow || (arched && side == 1))
                    sprite.Set(x, y - 1, face.Ink);
            }
            sprite.Set(x - side, y, face.Ink);
            sprite.Set(x - 2 * side, y, face.Ink);
        }

        sprite.Fill(cx - (smirk ? 2 : 1), cy + 3, smirk ? 4 : 3, 1, face.Ink);
        sprite.Set(cx + 2, cy + 2, face.Ink);
        if (lift)
            sprite.Set(cx + 3, cy + 1, face.Ink);
    }
}
