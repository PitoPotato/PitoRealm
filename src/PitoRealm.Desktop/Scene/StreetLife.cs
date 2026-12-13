using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

/// <summary>Deterministic neighbourhood simulation. One tick is 100 ms, one unit is one street pixel.</summary>
internal sealed class StreetLife
{
    internal enum Moment { Chat, Think, Gift, Hum, Stroll }
    internal sealed class Walker(int id, double x, int sign, string? kind)
    {
        public int Id { get; } = id;
        public string? Kind { get; } = kind;
        public double X = x;
        public int Facing = sign;
        public int LastFriend = -1;
        public int RestUntil, AvailableAt, WaveUntil;
        public int Encounters;
        public double Pace => 0.45 + Id % 4 * 0.09;
        public bool Moving, InTransit, Seated;
        public int LastRide = -1;
        public int Pixel => (int)Math.Round(X);
        public void StepTo(double target, double speed)
        {
            double dx = target - X;
            Moving = Math.Abs(dx) > 0.01;
            if (!Moving) return;
            Facing = Math.Sign(dx);
            X += Math.Clamp(dx, -speed, speed);
        }
    }

    internal enum Icon
    {
        Heart, Apple, Idea, Music, Sun, Moon, Star, Cat, Fish, Coffee, Smile,
        Seedling, Rain, Umbrella, Fire, Clock, Planet, Rocket, Bread, Bell, Flower
    }

    internal sealed record Exchange(Moment Kind, Walker Lead, Walker? Other, int Start, int Center,
        int Direction, Icon[] Icons, int Duration)
    {
        public bool Solo => Other is null;
        public int SpeakAt => Solo ? 2 : 13;
        public int End => Start + Duration;
        public (Walker Person, Icon Symbol, int Age)? Signal(int now)
        {
            int offset = now - Start - SpeakAt;
            if (offset < 0) return null;
            if (Solo) return offset < 17 ? (Lead, Icons[0], offset) : null;
            if (Kind == Moment.Gift && offset >= 28)
                return offset is >= 37 and < 51 ? (Other!, Icon.Heart, offset - 37) : null;
            int beat = offset / 14;
            if (beat >= Icons.Length || offset % 14 >= 12) return null;
            return (beat % 2 == 0 ? Lead : Other!, Icons[beat], offset % 14);
        }
    }

    private static readonly Icon[][] Local =
    [
        [Icon.Fire,Icon.Bread,Icon.Smile],
        [Icon.Seedling,Icon.Flower,Icon.Heart],
        [Icon.Bell,Icon.Music,Icon.Smile],
        [Icon.Cat,Icon.Fish,Icon.Heart],
        [Icon.Clock,Icon.Coffee,Icon.Smile],
        [Icon.Rain,Icon.Umbrella,Icon.Heart],
        [Icon.Planet,Icon.Rocket,Icon.Star]
    ];
    private static readonly Icon[] Dream =
        [Icon.Moon, Icon.Apple, Icon.Idea, Icon.Bread, Icon.Coffee, Icon.Sun, Icon.Star];
    private static readonly Icon[][] Chatter =
    [
        [Icon.Rain,Icon.Sun,Icon.Flower],
        [Icon.Coffee,Icon.Bread,Icon.Heart],
        [Icon.Moon,Icon.Star,Icon.Smile],
        [Icon.Flower,Icon.Heart,Icon.Smile]
    ];

    private readonly int left, right;
    private readonly Era era;
    private readonly Random random;
    private int next, nextSolo, exchangeCount, soloCount;
    public Walker[] People { get; }
    public Exchange? Current { get; private set; }
    public event Action<Exchange>? Started;

    public StreetLife(Era era, int width, Walker[] people, int seed, int origin = 0)
    {
        this.era = era;
        left = origin + 6;
        right = origin + Math.Max(width, 23) - 6;
        People = people;
        random = new Random(seed);
    }

    public void Step(int now, bool allowNew = true)
    {
        if (Current is { } done && now >= done.End)
        {
            done.Lead.AvailableAt = now + (done.Solo && People.Length > 1 ? 10 : 42);
            if (done.Other is { } friend)
            {
                friend.AvailableAt = now + 42;
                if (done.Kind != Moment.Stroll)
                {
                    done.Lead.Facing = -1;
                    friend.Facing = 1;
                }
            }
            Current = null;
            next = now + random.Next(12, 19);
        }
        if (allowNew && Current == null && now >= next && People.Length > 0)
        {
            Current = Choose(now);
            if (Current != null) Started?.Invoke(Current);
            else next = now + 6;
        }

        foreach (var person in People)
        {
            if (person.InTransit) continue;
            person.Moving = false;
            if (Current is { } pair && (person == pair.Lead || person == pair.Other)) continue;
            if (now < person.RestUntil) continue;
            if (person.X <= left || person.X >= right)
            {
                person.Facing = person.X <= left ? 1 : -1;
                person.X = Math.Clamp(person.X, left + 0.1, right - 0.1);
                person.RestUntil = now + random.Next(7, 20);
                continue;
            }
            if (random.Next(145) == 0) { person.RestUntil = now + random.Next(8, 21); continue; }
            person.StepTo(person.Facing == 1 ? right : left, person.Pace);
        }
        if (Current is not { Other: { } partner } meet) return;
        int t = now - meet.Start;
        var a = meet.Lead;
        if (meet.Kind == Moment.Stroll && t >= meet.Duration - 29)
        {
            double center = Math.Clamp(meet.Center + meet.Direction * (t - meet.Duration + 29) * 0.72, left + 5, right - 5);
            a.StepTo(center - 5, 0.85);
            partner.StepTo(center + 5, 0.85);
            a.Facing = partner.Facing = meet.Direction;
        }
        else
        {
            a.StepTo(meet.Center - 5, 1.05);
            partner.StepTo(meet.Center + 5, 1.05);
            a.Facing = 1;
            partner.Facing = -1;
        }
    }

    private Exchange? Choose(int now)
    {
        Walker? first = null, second = null;
        double best = double.NegativeInfinity;
        if (now >= nextSolo || People.Length == 1)
        {
            // Prefer neighbours who face one another and haven't spoken recently.
            foreach (var a in People)
                foreach (var b in People)
                {
                    if (a.InTransit || b.InTransit || a.X >= b.X || b.X - a.X > 30 || a.AvailableAt > now || b.AvailableAt > now) continue;
                    double score = 30 - Math.Abs(b.X - a.X - 14) + (a.Facing > b.Facing ? 12 : 0)
                        - (a.LastFriend == b.Id ? 34 : 0) - 6 * (a.Encounters + b.Encounters);
                    if (score <= best) continue;
                    (first, second, best) = (a, b, score);
                }
        }
        if (first != null && second != null)
        {
            int center = Math.Clamp((first.Pixel + second.Pixel) / 2, left + 5, right - 5);
            first.LastFriend = second.Id;
            second.LastFriend = first.Id;
            first.Encounters++;
            second.Encounters++;
            first.WaveUntil = now + 14;
            second.WaveUntil = now + 14;
            var kind = (exchangeCount % 3) switch { 1 => Moment.Gift, 2 => Moment.Stroll, _ => Moment.Chat };
            Icon[] icons = kind switch
            {
                Moment.Chat when exchangeCount == 0 => Local[(int)era],
                Moment.Chat => Chatter[random.Next(Chatter.Length)],
                Moment.Gift => [Icon.Apple, Icon.Smile],
                _ => [Icon.Sun, Icon.Smile]
            };
            exchangeCount++;
            int duration = kind == Moment.Stroll ? 72 : kind == Moment.Gift ? 66 : 58;
            nextSolo = now + duration + 42;
            return new(kind, first, second, now, center, center < (right + left) / 2 ? 1 : -1, icons, duration);
        }
        // Never strand a lone walker waiting for a partner.
        Walker? alone = null;
        foreach (var a in People)
        {
            if (a.InTransit || a.AvailableAt > now) continue;
            double space = Math.Min(a.X - left, right - a.X);
            foreach (var b in People)
                if (a != b) space = Math.Min(space, Math.Abs(a.X - b.X));
            double score = space - a.Encounters * 3;
            if (score > best) { best = score; alone = a; }
        }
        if (alone == null) return null;
        int count = soloCount++;
        bool hum = count % 3 == 1;
        Icon icon = hum ? Icon.Music : Dream[((int)era + count) % Dream.Length];
        alone.Encounters++;
        nextSolo = now + 20;
        return new(hum ? Moment.Hum : Moment.Think, alone, null, now, alone.Pixel, alone.Facing,
            [icon], 22);
    }
}
