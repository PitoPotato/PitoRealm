using System.Text.Json;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private const int Frames=360;

    // Pick a preview take with all five interactions. The simulation itself never
    // requires a minimum crowd size or forces a partner from across the street.
    private int ChooseTake()
    {
        int best=-1, bestScore=int.MinValue;
        for(int seed=0;seed<160;seed++)
        {
            int score=0;
            var population=Population(seed+161*(int)era);
            var events=new List<StreetLife.Exchange>();
            population.Started+=events.Add;
            for(int t=0;t<Frames;t++)
            {
                population.Step(t,events.Count<5);
                if(population.Current is not { } current) continue;
                foreach(var p in population.People)
                    if(p!=current.Lead && p!=current.Other && Math.Abs(p.Pixel-current.Center)<10) score-=2;
            }
            if(events.Count!=5 || events[^1].End>=Frames ||
                events.Select(e=>e.Kind).Distinct().Count()!=5) continue;
            score+=events.SelectMany(e=>new[] {e.Lead.Id,e.Other?.Id??0}).Distinct().Count()*35;
            score+=events.Select(e=>e.Center/48).Distinct().Count()*25;
            if(score>bestScore) (bestScore,best)=(score,seed+161*(int)era);
        }
        if(best==-1) throw new Exception("No complete take");
        return best;
    }
    private static string ImageData(PixelCanvas image) => "data:image/png;base64,"+Convert.ToBase64String(Png(image));

    private object Sequence(string folder)
    {
        var town = new PixelCanvas(W*12,H*10);
        var actors = new PixelCanvas(W*12,H*(Frames/12));
        var bubbles = new PixelCanvas(W*12,H*(Frames/12));
        var proof = new PixelCanvas(W*4,H*4*8);
        var population = Population(ChooseTake());
        var events=new List<StreetLife.Exchange>();
        population.Started+=events.Add;
        int row=0;
        for(int t=0;t<Frames;t++)
        {
            int dx=t%12*W, dy=t/12*H;
            population.Step(t,events.Count<5);
            if(t<120)
            {
                Scenery(t);
                Place(town,canvas,dx,dy);
            }
            canvas.Clear();
            Neighbours(population,t);
            Place(actors,canvas,dx,dy);
            canvas.Clear();
            Bubbles(population,t);
            Place(bubbles,canvas,dx,dy);
            if (population.Current is { } e && (t-e.Start==e.SpeakAt+6 ||
                !e.Solo && t-e.Start==e.SpeakAt+19 || e.Kind==StreetLife.Moment.Gift && t-e.Start==55) && row<8)
            {
                Scenery(t);
                Neighbours(population,t);
                Bubbles(population,t);
                Place(proof,canvas,0,H*4*row++,4);
            }
        }
        var moments=events.Select(e=>new {
            type=e.Kind.ToString(), start=e.Start, end=Math.Min(Frames,e.End), focus=e.Center,
            lead=e.Lead.Id, other=e.Other?.Id, at=e.Start+e.SpeakAt
        }).ToArray();
        Console.WriteLine($"{era}: {string.Join(", ",moments.Select(m=>$"{m.type} {m.lead}/{m.other} @{m.start}-{m.end}"))}");
        File.WriteAllBytes(Path.Combine(folder,era+".png"),Png(proof));
        Scenery(0,false);
        return new { town=ImageData(town),actors=ImageData(actors),bubbles=ImageData(bubbles),original=ImageData(canvas),moments };
    }

    private static void Export(string folder)
    {
        var data = Enum.GetValues<Era>().Select(era=>new CityPainter(era).Sequence(folder)).ToArray();
        var html=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Preview.html"));
        File.WriteAllText(Path.Combine(folder,"PitoRealm-Living-Street.html"),html.Replace("/*DATA*/",JsonSerializer.Serialize(data)));
    }
}
