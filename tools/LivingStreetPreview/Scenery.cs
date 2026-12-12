using PitoRealm.Core;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    // Preview harness, independent of the live save and desktop process.
    private const int Width = 480, Height = 40, StripGround = 29, WorldGround = 30, WorldArtFloor = 36;
    private const int W = 256, H = 34;
    private readonly PixelCanvas canvas = new(W,H);
    private readonly PixelCanvas landscape = new(W,H);
    private readonly Era era;
    private readonly WorldCatalogItem[] sites;

    public CityPainter(Era era)
    {
        this.era = era;
        sites = WorldRules.Catalog.Where(s => s.Era == era).ToArray();
        PaintWorldLandscape(landscape, era, WorldGround);
        for (int x = 0; x < W; x++)
        {
            for (int y = 0; y < WorldGround; y++)
                landscape.Set(x,y,Rgba.Over(landscape.Get(x,y),0xFF172638));
            landscape.Set(x,30,x%5==0 ? 0xFF8E9399:0xFFA3A7AD);
            landscape.Fill(x,31,1,2,0xFF3A3E45);
            landscape.Set(x,33,0xFF272A30);
        }
    }

    private int Center(int index) => (2*index+1)*W/(2*sites.Length);

    private void Scenery(int tick, bool animate=true, bool powered=true)
    {
        landscape.Pixels.CopyTo(canvas.Pixels,0);
        ResetBuildingGlow();
        for (int i=0;i<sites.Length;i++)
            DrawSite(sites[i], Center(i),tick,animate,powered);
        CompositeBuildingGlow();
    }

    private static BitmapSource Bitmap(PixelCanvas frame) =>
        BitmapSource.Create(frame.Width,frame.Height,96,96,PixelFormats.Bgra32,null,frame.Pixels,4*frame.Width);

    private static byte[] Png(PixelCanvas frame)
    {
        using var stream=new MemoryStream();
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(Bitmap(frame)));
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static void Place(PixelCanvas sheet, PixelCanvas src, int left, int top, int scale=1)
    {
        if (left<0 || top<0 || left+src.Width*scale>sheet.Width || top+src.Height*scale>sheet.Height)
            throw new ArgumentOutOfRangeException(nameof(left));
        for (int y=0;y<src.Height;y++)
        {
            if (scale==1)
                src.Pixels.AsSpan(y*src.Width,src.Width).CopyTo(sheet.Pixels.AsSpan((top+y)*sheet.Width+left));
            else
                for(int x=0;x<src.Width;x++)
                    sheet.Fill(left+x*scale,top+y*scale,scale,scale,src.Get(x,y));
        }
    }

    private static void CheckSites(string folder)
    {
        var sheet=new PixelCanvas(W*5,H*5*7);
        int count=0;
        foreach (var era in Enum.GetValues<Era>())
        {
            var p = new CityPainter(era);
            p.Scenery(0,false);
            // Check each moving site against its own first frame, excluding adjacent plots.
            p.Scenery(0);
            var first = p.canvas.Pixels.ToArray();
            var changes=new int[p.sites.Length];
            for (int t=0;t<120;t++)
            {
                p.Scenery(t);
                if(t==18) Place(sheet,p.canvas,0,(int)era*H*5,5);
                for(int i=0;i<p.sites.Length;i++)
                {
                    int changed=0;
                    int cx=p.Center(i);
                    for(int y=0;y<30;y++)
                    for(int x=cx-16;x<cx+16;x++)
                        if (p.canvas.Get(x,y)!=first[y*W+x]) changed++;
                    if(changed>0) changes[i]++;
                }
            }
            p.Scenery(120);
            if(!first.SequenceEqual(p.canvas.Pixels)) throw new Exception("Loop seam");
            p.Scenery(0,true,false);
            var unpowered=p.canvas.Pixels.ToArray();
            p.Scenery(68,true,false);
            if(!unpowered.SequenceEqual(p.canvas.Pixels)) throw new Exception("Power-off mismatch");
            Console.WriteLine($"{era}: {string.Join(", ",changes)}");
            if(changes.Any(n=>n==0)) throw new Exception("Motion missing");
            count+=changes.Length;
        }
        Console.WriteLine($"{count} buildings checked");
        File.WriteAllBytes(Path.Combine(folder,"buildings.png"),Png(sheet));
    }
    [STAThread]
    public static void Main(string[] args)
    {
        string folder=args[0];
        Directory.CreateDirectory(folder);
        CheckSites(folder);
        Export(folder);
        SaveSample(folder);
    }
}
