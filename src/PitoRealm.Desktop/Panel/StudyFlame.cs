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
    internal const int FrameCount = 14;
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

    private static readonly (int X, int Y)[] FacePixels =
    [
        (-4, -2), (-4, -1), (-3, -1), (-3, 0), (-2, 0),
        (4, -2), (4, -1), (3, -1), (3, 0), (2, 0),
        (-1, 3), (0, 3), (1, 3), (2, 2)
    ];

    private static readonly Lazy<BitmapSource[]>[] Frames = Palettes
        .Select(palette => new Lazy<BitmapSource[]>(() => Load(palette))).ToArray();

    internal static int StageFor(long milliseconds) => milliseconds switch
    {
        >= 360 * 60_000L => 5,
        >= 270 * 60_000L => 4,
        >= 180 * 60_000L => 3,
        >= 90 * 60_000L => 2,
        >= 45 * 60_000L => 1,
        _ => 0
    };

    internal static BitmapSource Image(int stage, int frame) => Frames[stage].Value[frame];

    internal static Color Accent(int stage)
    {
        uint rgb = Palettes[stage].Accent;
        return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }

    internal static string Name(int stage) => Palettes[stage].Name;

    private static BitmapSource[] Load(Palette palette)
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

            foreach (var (x, y) in FacePixels)
                pixels[(palette.FaceY + y) * Size + palette.FaceX + x] = palette.Face;

            BitmapSource sprite = BitmapSource.Create(Size, Size, 96, 96, PixelFormats.Bgra32, null, pixels, Stride);
            sprite.Freeze();
            frames[frame] = sprite;
        }
        return frames;
    }
}
