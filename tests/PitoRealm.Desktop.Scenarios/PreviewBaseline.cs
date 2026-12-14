using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Desktop.Scene;

/// <summary>
/// Compares the art preview sheet with a stored PNG, pixel for pixel. Any change to a building, landscape
/// or strip shows up here. After an intended art change, run with --update-baselines and commit the new PNG.
/// </summary>
internal static class PreviewBaseline
{
    private const string FileName = "preview-sheet.png";

    public static void Check(bool update, string? output)
    {
        PixelCanvas sheet = ScenePreview.RenderSheet();
        // A fully transparent pixel has no colour worth comparing, and PNG encoders may drop it.
        for (int index = 0; index < sheet.Pixels.Length; index++)
            if (sheet.Pixels[index] >> 24 == 0)
                sheet.Pixels[index] = 0;
        string path = Path.Combine(SourceDirectory(), "Baselines", FileName);
        if (update)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            Write(sheet.Pixels, sheet.Width, sheet.Height, path);
            Console.WriteLine($"UPDATED {Path.GetRelativePath(Environment.CurrentDirectory, path)}");
            return;
        }
        if (!File.Exists(path))
            throw new FileNotFoundException("Missing the preview baseline. Run with --update-baselines to create it.", path);

        var (expected, width, height) = Read(path);
        if (width != sheet.Width || height != sheet.Height)
            throw new InvalidDataException(
                $"The preview sheet is {sheet.Width}×{sheet.Height}; the baseline is {width}×{height}. " +
                "Run with --update-baselines if the change is intended.");

        var diff = new uint[expected.Length];
        int changed = 0;
        int left = width, top = height, right = -1, bottom = -1;
        for (int index = 0; index < expected.Length; index++)
        {
            if (expected[index] == sheet.Pixels[index])
            {
                diff[index] = sheet.Pixels[index] >> 24 == 0 ? 0 : 0x40FFFFFF & sheet.Pixels[index] | 0x30000000;
                continue;
            }
            changed++;
            diff[index] = 0xFFFF00FF;
            int x = index % width, y = index / width;
            left = Math.Min(left, x);
            top = Math.Min(top, y);
            right = Math.Max(right, x);
            bottom = Math.Max(bottom, y);
        }
        if (changed == 0)
        {
            Console.WriteLine($"PASS preview sheet matches the baseline ({width}×{height})");
            return;
        }

        string folder = output ?? Directory.CreateTempSubdirectory("PitoRealm-preview-").FullName;
        Write(sheet.Pixels, width, height, Path.Combine(folder, "preview-actual.png"));
        Write(diff, width, height, Path.Combine(folder, "preview-diff.png"));
        throw new InvalidDataException(
            $"{changed} preview pixels changed between ({left}, {top}) and ({right}, {bottom}). " +
            $"See preview-actual.png and preview-diff.png in {folder}. " +
            "Run with --update-baselines if the change is intended.");
    }

    private static string SourceDirectory([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;

    private static (uint[] Pixels, int Width, int Height) Read(string path)
    {
        using FileStream file = File.OpenRead(path);
        BitmapSource frame = new PngBitmapDecoder(file, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        if (frame.Format != PixelFormats.Bgra32)
            frame = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var pixels = new uint[frame.PixelWidth * frame.PixelHeight];
        frame.CopyPixels(pixels, frame.PixelWidth * 4, 0);
        return (pixels, frame.PixelWidth, frame.PixelHeight);
    }

    private static void Write(uint[] pixels, int width, int height, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4)));
        using FileStream file = File.Create(path);
        encoder.Save(file);
    }
}
