using System.Diagnostics;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;

namespace PitoRealm.Portable;

internal sealed class StreetImage : IDisposable
{
    private readonly CityPainter painter = new();
    private readonly Stopwatch animation = Stopwatch.StartNew();
    public WriteableBitmap Bitmap { get; } = new(new PixelSize(CityPainter.Width, CityPainter.Height),
        new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);

    public unsafe void Draw(CitySnapshot city)
    {
        uint[] pixels = painter.Paint(city, elapsed: animation.Elapsed);
        using ILockedFramebuffer frame = Bitmap.Lock();
        for (int y = 0; y < CityPainter.Height; y++)
        {
            var row = new Span<uint>((byte*)frame.Address + y * frame.RowBytes, CityPainter.Width);
            pixels.AsSpan(y * CityPainter.Width, CityPainter.Width).CopyTo(row);
        }
    }

    public void Dispose() => Bitmap.Dispose();
}
