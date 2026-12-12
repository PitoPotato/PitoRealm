using PitoRealm.Core;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private static void SaveSample(string folder)
    {
        var artist=new CityPainter(Era.Medieval);
        var life=artist.Population(artist.ChooseTake());
        var gif=new GifBitmapEncoder();
        var colors=new Dictionary<uint,byte>();
        BitmapPalette? palette=null;
        const int size=4;
        for(int frame=0;frame<180;frame++)
        {
            life.Step(frame);
            artist.Scenery(frame);
            artist.Neighbours(life,frame);
            artist.Bubbles(life,frame);
            var canvas=artist.canvas;
            for(int i=0;i<W*H;i++)
                if(canvas.Pixels[i]>>24<255) canvas.Pixels[i]=Rgba.Over(canvas.Pixels[i],0xFF18263B);
            if(palette==null)
            {
                // Reserve the original sprite and icon colours before quantising the sky.
                var swatches=new PixelCanvas(21*17,24);
                foreach(var icon in Enum.GetValues<StreetLife.Icon>())
                    StreetSpeech.Draw(swatches,(int)icon*17+8,icon,3,false);
                uint[] shades=swatches.Pixels.Where(n=>n!=0)
                    .Concat(EraMaterialsForSample()).Concat(Skin).Concat(Hair)
                    .Concat(canvas.Pixels.GroupBy(n=>n).OrderByDescending(g=>g.Count()).Select(g=>g.Key))
                    .Distinct().Take(256).ToArray();
                palette=new BitmapPalette(shades.Select(c=>Color.FromRgb((byte)(c>>16),(byte)(c>>8),(byte)c)).ToList());
                for(int i=0;i<shades.Length;i++) colors[shades[i]]=(byte)i;
            }
            byte[] pixels=new byte[W*H*size*size];
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                uint c=canvas.Get(x,y);
                if(!colors.TryGetValue(c,out byte index))
                {
                    int closest=int.MaxValue;
                    for(int i=0;i<palette.Colors.Count;i++)
                    {
                        Color color=palette.Colors[i];
                        int r=color.R-(byte)(c>>16),g=color.G-(byte)(c>>8),b=color.B-(byte)c;
                        int distance=r*r+g*g+b*b;
                        if(distance<closest){ closest=distance; index=(byte)i; }
                    }
                    colors[c]=index;
                }
                for(int j=0;j<size;j++)
                    pixels.AsSpan((y*size+j)*W*size+x*size,size).Fill(index);
            }
            var bitmap=BitmapSource.Create(W*size,H*size,96,96,PixelFormats.Indexed8,palette,pixels,W*size);
            gif.Frames.Add(BitmapFrame.Create(bitmap));
        }
        using var output=new MemoryStream();
        gif.Save(output);
        byte[] bytes=output.ToArray();
        int afterHeader=13+((bytes[10]&128)==0 ? 0:3*(2<<(bytes[10]&7)));
        using var file=File.Create(Path.Combine(folder,"Street.gif"));
        file.Write(bytes.AsSpan(0,afterHeader));
        file.Write([0x21,0xff,0x0b]);
        file.Write("NETSCAPE2.0"u8);
        file.Write([3,1,0,0,0]);
        // WPF omits frame delays on newly encoded GIFs. Set the 100 ms delay at
        // image block boundaries, leaving the indexed colour data untouched.
        int offset=afterHeader;
        while (bytes[offset]==0x2c)
        {
            file.Write([0x21,0xf9,4,4,10,0,0,0]);
            int begin=offset;
            byte flags=bytes[offset+9];
            offset+=11+((flags&128)==0 ? 0:3*(2<<(flags&7)));
            while(bytes[offset]!=0) offset+=1+bytes[offset];
            file.Write(bytes.AsSpan(begin,++offset-begin));
        }
        if (bytes[offset]!=0x3b) throw new InvalidDataException("Unexpected GIF block");
        file.WriteByte(0x3b);

        static IEnumerable<uint> EraMaterialsForSample()
        {
            foreach(char c in "#swhrtabdle")
                yield return EraMaterials[(int)Era.Medieval].Color(c,true);
        }
    }
}
