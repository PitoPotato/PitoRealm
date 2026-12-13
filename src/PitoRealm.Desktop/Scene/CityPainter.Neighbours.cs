using PitoRealm.Core;
using static PitoRealm.Desktop.Scene.StreetLife;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private void Neighbours(StreetLife life, int now)
    {
        var exchange = life.Current;
        var speech = exchange?.Signal(now);
        int t = now - (exchange?.Start ?? 0);
        const int y = WorldGround - 7;
        const uint edge = 0xFF192435, coral = 0xFFFF8177;
        foreach (var p in life.People)
        {
            if (p.Seated) continue;
            bool lead = p == exchange?.Lead, other = p == exchange?.Other;
            bool engaged = lead || other;
            int x = p.Pixel;
            int lane = engaged ? 0 : p.Id % 2;
            bool passing = false;
            if (!engaged)
                foreach (var q in life.People)
                    if (p != q && Math.Abs(q.X - p.X) < 8 && p.Facing != q.Facing) passing = true;
            if (!engaged && exchange != null && Math.Abs(exchange.Center - x) < 12) lane = 2;
            if (engaged) continue;
            DrawWalker(p, x, y + lane, passing && now % 12 < 6, false, false);
        }
        if (exchange == null) return;
        foreach (var p in life.People)
        {
            if (p != exchange.Lead && p != exchange.Other) continue;
            bool speaker = speech?.Person == p, alone = exchange.Solo;
            int dy = 0;
            if (speaker && !alone && (t % 11 is 0 or 1)) dy = -1;
            if (!speaker && !alone && (t % 24 is 6 or 7)) dy = 1;
            if (exchange.Kind == Moment.Hum) dy = t % 6 < 3 ? -1 : 0;
            bool waving = !alone && !p.Moving && now < p.WaveUntil;
            bool hand = speaker || alone || exchange.Kind == Moment.Gift && t >= 36;
            DrawWalker(p, p.Pixel, y + dy, waving, hand, speaker && !alone);
        }
        if (exchange.Kind == Moment.Gift && t >= 36 && t < 51)
        {
            double u = Math.Clamp((t - 40) / 9d, 0, 1);
            int x = exchange.Center - 2 + (int)Math.Round(4 * u);
            int h = y + 2 - (int)Math.Round(8 * u * (1 - u) * 4);
            canvas.Fill(x - 1, h - 1, 3, 3, edge);
            canvas.Fill(x - 1, h, 3, 1, coral);
            canvas.Set(x, h + 1, coral);
            canvas.Set(x + 1, h - 1, 0xFFA2E38E);
        }

        void DrawWalker(Walker p, int x, int top, bool wave, bool hand, bool speak)
        {
            int f = p.Facing;
            int step = (now / 2 + p.Id) % 4;
            int row = top + 6;
            canvas.Fill(x - 3, row + 1, 7, 1, 0x98202A34);
            DrawResident(x - 2, top, p.Id, f > 0, step, p.Kind, p.Moving ? ResidentActivity.Walking : ResidentActivity.Resting);
            uint skin = Skin[p.Id % Skin.Length];
            if (wave || hand)
            {
                int py = wave ? top + 1 - step % 2 : top + 2 + (speak ? step % 2 : 0);
                canvas.Fill(x + f * 3, py, 1, top + 4 - py, edge);
                canvas.Set(x + f * 3, py, skin);
                if (wave) canvas.Set(x + f * 4, py, skin);
            }
        }
    }

    private void Bubbles(StreetLife life, int now)
    {
        if (life.Current is { } e && e.Signal(now) is { } s)
            StreetSpeech.Draw(canvas, s.Person.Pixel, s.Symbol, s.Age, e.Solo && e.Kind == Moment.Think);
    }
}
