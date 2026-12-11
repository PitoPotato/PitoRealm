using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PitoRealm.Desktop.Panel;

/// <summary>Devkidd's animated fires with a pixel face inside their bright centers.</summary>
internal static class StudyFlame
{
    private const int Size = 32;
    private const int Stride = Size * sizeof(uint);
    private const string ResourcePrefix = "PitoRealm.Desktop.Assets.StudyFlame.";
    private const int FrameCount = 14;
    private const int SleepCycleFrames = FrameCount * 5;
    private const int FirstSleepGlyphFrame = 16;
    private const int SleepGlyphLifetime = 18;
    private const int SleepGlyphSpacing = 7;
    private const int SleepGlyphCount = 3;
    internal static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(100);

    private sealed record Palette(string Sheet, string Name, uint Accent, uint Face, int FaceX, int FaceY);

    private static readonly Palette[] Palettes =
    [
        new("Yellow", "Golden", 0xFFEFD8A6, 0xFF42252C, 15, 25), // Group 6 - 2
        new("Red", "Scarlet", 0xFFFFD6B3, 0xFF491D32, 16, 25), // Group 4 - 2
        new("Purple", "Violet", 0xFFF3DAFF, 0xFF321B48, 16, 25), // Group 5 - 2
        new("Blue", "Blue", 0xFFE0F3FF, 0xFF152144, 15, 24), // Group 7 - 2
        new("Green", "Green", 0xFFD5FCEA, 0xFF193D31, 16, 25), // Group 4 - 2
        new("White", "White", 0xFFF0EFFF, 0xFF363745, 15, 24) // Group 7 - 2
    ];

    private static readonly Palette RestPalette = Palettes[0] with
    {
        Name = "Sleeping gray",
        Accent = 0xFFD2D2D2,
        Face = 0xFF333333
    };

    private static readonly (int X, int Y)[] FacePixels =
    [
        (-4, -2), (-4, -1), (-3, -1), (-3, 0), (-2, 0),
        (4, -2), (4, -1), (3, -1), (3, 0), (2, 0),
        (-1, 3), (0, 3), (1, 3), (2, 2)
    ];

    private static readonly (int X, int Y)[] SleepingFacePixels =
    [
        (-5, -2), (-4, -1), (-3, -1), (-2, -2),
        (2, -2), (3, -1), (4, -1), (5, -2),
        (0, 1), (-1, 2), (1, 2), (0, 3)
    ];

    private static readonly (int X, int Y)[] SmallSleepGlyph =
    [
        (0, 0), (1, 0), (2, 0),
        (1, 1),
        (0, 2), (1, 2), (2, 2)
    ];

    private static readonly (int X, int Y)[] LargeSleepGlyph =
    [
        (0, 0), (1, 0), (2, 0), (3, 0),
        (2, 1), (3, 1), (1, 2), (2, 2), (0, 3), (1, 3),
        (0, 4), (1, 4), (2, 4), (3, 4)
    ];

    private static readonly Lazy<BitmapSource[]>[] Frames = Palettes
        .Select(palette => new Lazy<BitmapSource[]>(() => Load(palette))).ToArray();
    private static readonly Lazy<BitmapSource[]> RestFrames = new(LoadSleepLoop);

    internal static int StageFor(long milliseconds) => milliseconds switch
    {
        >= 360 * 60_000L => 5,
        >= 270 * 60_000L => 4,
        >= 180 * 60_000L => 3,
        >= 90 * 60_000L => 2,
        >= 45 * 60_000L => 1,
        _ => 0
    };

    internal static BitmapSource Image(int stage, int frame, bool resting) =>
        resting ? RestFrames.Value[frame] : Frames[stage].Value[frame];

    internal static int NextFrame(int frame, bool resting) =>
        (frame + 1) % (resting ? SleepCycleFrames : FrameCount);

    internal static Brush ClockBrush(int stage, bool resting)
    {
        uint rgb = (resting ? RestPalette : Palettes[stage]).Accent;
        var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        brush.Freeze();
        return brush;
    }

    internal static string MascotName(int stage, bool resting) =>
        resting ? $"{RestPalette.Name} flame" : $"{Palettes[stage].Name} study flame";

    private static BitmapSource[] LoadSleepLoop()
    {
        BitmapSource[] sleeping = Load(RestPalette, sleeping: true);
        var frames = new BitmapSource[SleepCycleFrames];
        var pixels = new uint[Size * Size];
        int end = FirstSleepGlyphFrame + (SleepGlyphCount - 1) * SleepGlyphSpacing + SleepGlyphLifetime;
        for (int frame = 0; frame < frames.Length; frame++)
        {
            BitmapSource flame = sleeping[frame % FrameCount];
            if (frame < FirstSleepGlyphFrame || frame >= end)
            {
                frames[frame] = flame;
                continue;
            }

            flame.CopyPixels(pixels, Stride, 0);
            for (int glyph = 0; glyph < SleepGlyphCount; glyph++)
                DrawSleepGlyph(pixels, frame - FirstSleepGlyphFrame - glyph * SleepGlyphSpacing);
            frames[frame] = FreezeSprite(pixels);
        }
        return frames;
    }

    private static void DrawSleepGlyph(uint[] pixels, int age)
    {
        if (age is < 0 or >= SleepGlyphLifetime)
            return;

        int left = 27 + age / 12;
        int top = 19 - age;
        uint opacity = (uint)Math.Min(230, Math.Min((age + 2) * 60, (SleepGlyphLifetime - age) * 45));
        uint color = (opacity << 24) | 0x00E6E6E6;
        foreach (var (x, y) in age < 6 ? SmallSleepGlyph : LargeSleepGlyph)
            pixels[(top + y) * Size + left + x] = color;
    }

    private static BitmapSource[] Load(Palette palette, bool sleeping = false)
    {
        string resource = ResourcePrefix + palette.Sheet + ".png";
        using Stream stream = typeof(StudyFlame).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidDataException($"Missing study flame sprite sheet: {resource}");
        BitmapSource sheet = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (sheet.PixelWidth != FrameCount * Size || sheet.PixelHeight != Size)
            throw new InvalidDataException($"Unexpected dimensions for study flame sprite sheet: {resource}");

        var source = new FormatConvertedBitmap(sheet, PixelFormats.Bgra32, null, 0);
        var frames = new BitmapSource[FrameCount];
        for (int frame = 0; frame < frames.Length; frame++)
        {
            var pixels = new uint[Size * Size];
            source.CopyPixels(new Int32Rect(frame * Size, 0, Size, Size), pixels, Stride, 0);

            if (sleeping)
            {
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = RestShade(pixels[i]);
            }

            foreach (var (x, y) in sleeping ? SleepingFacePixels : FacePixels)
                pixels[(palette.FaceY + y) * Size + palette.FaceX + x] = palette.Face;

            frames[frame] = FreezeSprite(pixels);
        }
        return frames;
    }

    private static BitmapSource FreezeSprite(uint[] pixels)
    {
        BitmapSource sprite = BitmapSource.Create(Size, Size, 96, 96, PixelFormats.Bgra32, null, pixels, Stride);
        sprite.Freeze();
        return sprite;
    }

    private static uint RestShade(uint pixel)
    {
        uint red = (pixel >> 16) & 0xFF;
        uint green = (pixel >> 8) & 0xFF;
        uint blue = pixel & 0xFF;
        uint luma = (54 * red + 183 * green + 19 * blue) >> 8;
        uint gray = 22 + (luma * 176 >> 8);
        return (pixel & 0xFF000000) | (gray << 16) | (gray << 8) | gray;
    }
}
