using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Desktop.Scene;

namespace PitoRealm.Desktop.Panel;

internal static class StudyStreakMedal
{
    private static uint Accent(int milestone) => milestone switch
    {
        1 => 0xFFC38C72,
        2 => 0xFFE4A789,
        3 => 0xFFC2D2D9,
        5 => 0xFF86CBA2,
        7 => 0xFF96ADEC,
        10 => 0xFFC3A1E9,
        14 => 0xFFFFD48F,
        21 => 0xFFFFB372,
        30 => 0xFFF28EA3,
        45 => 0xFF73DAD1,
        60 => 0xFFABD8FF,
        90 => 0xFFF4ECFF,
        _ => 0xFF8BA8AF
    };

    public static Brush FrameBrush(int milestone)
    {
        uint color = Accent(milestone);
        var brush = new SolidColorBrush(Color.FromRgb((byte)(color >> 16), (byte)(color >> 8), (byte)color));
        brush.Freeze();
        return brush;
    }

    public static BitmapSource Draw(int current, int milestone)
    {
        string count = current.ToString(CultureInfo.InvariantCulture);
        int numberWidth = PixelCanvas.TextWidth(count);
        int width = Math.Max(17, numberWidth + 8);
        int center = width / 2;
        uint rim = Accent(milestone);
        uint shade = Rgba.Shade(rim, 0.55);
        var canvas = new PixelCanvas(width, 18);

        canvas.Fill(center - 4, 0, 9, 2, shade);
        canvas.Fill(center - 3, 1, 7, 3, rim);
        canvas.Fill(center - 1, 1, 3, 2, shade);

        canvas.Fill(4, 4, width - 8, 14, shade);
        canvas.Fill(2, 5, width - 4, 12, shade);
        canvas.Fill(1, 7, width - 2, 8, shade);
        canvas.Fill(4, 4, width - 8, 12, rim);
        canvas.Fill(2, 5, width - 4, 10, rim);
        canvas.Fill(1, 7, width - 2, 6, rim);
        uint face = Rgba.Shade(rim, 0.24);
        canvas.Fill(4, 6, width - 8, 8, face);
        canvas.Fill(3, 7, width - 6, 6, face);
        canvas.Text((width - numberWidth) / 2, 8, count, 0xFFFFF4DA);

        // A 48 DPI source gives each pixel a 2 DIP square at its natural size.
        BitmapSource image = BitmapSource.Create(width, canvas.Height, 48, 48, PixelFormats.Bgra32,
            null, canvas.Pixels, width * sizeof(uint));
        image.Freeze();
        return image;
    }
}
