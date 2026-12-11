using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private const uint AlienSignal = 0xFFDF9AFF;
    private const uint RaidSignal = 0xFFFF796D;
    private const uint RiotSignal = 0xFFFFB253;
    private const uint ThreatEdge = 0xFF281E2E;
    private static readonly string[] HostileChevron = ["#.#", ".#."];

    private void PaintThreatSignal(WorldEventView episode, TimeSpan elapsed)
    {
        bool approaching = episode.Stage == WorldEventStage.Warning;
        bool alien = WorldRules.Events.Any(rule => rule.Id == episode.Id && rule.Attacker == WorldUnitKind.Alien);
        uint signal = alien ? AlienSignal : approaching ? PowerInk : episode.Kind == WorldEventKind.Riot ? RiotSignal : RaidSignal;
        uint edge = Rgba.Shade(signal, approaching ? 0.55 : 0.80);
        canvas.Fill(0, 0, canvas.Width, 1, edge);
        for (int x = 0; x + 9 < canvas.Width; x += 25)
            canvas.Fill(x, 1, 8, 1, Rgba.Shade(edge, 0.66));
        canvas.Fill(3, 3, 11, 9, StatusBackground);
        double pulse = elapsed == TimeSpan.Zero ? 1 : 0.88 + 0.12 * Math.Sin(elapsed.TotalSeconds * 3.5);
        uint marker = Rgba.Shade(signal, pulse);
        canvas.Fill(7, 4, 3, 4, marker);
        canvas.Fill(7, 9, 3, 1, marker);
    }

    private void DrawHostile(WorldUnitView unit, int x, int y, TimeSpan elapsed)
    {
        bool aerial = unit.Kind is WorldUnitKind.Alien or WorldUnitKind.Drone;
        int top = aerial ? y - 9 : y - 2;
        if (aerial && elapsed != TimeSpan.Zero)
            top += (int)Math.Round(Math.Sin(elapsed.TotalSeconds * 3 + unit.Id));
        uint signal = unit.Kind == WorldUnitKind.Alien ? AlienSignal : RaidSignal;
        int pulse = elapsed == TimeSpan.Zero ? 105 :
            104 + (int)Math.Round(22 * Math.Sin(elapsed.TotalSeconds * 4 + unit.Id));
        Halo(x, top + 4, signal, aerial ? 8 : 6, pulse);
        Shape(canvas, x - 1, top - 3, HostileChevron, signal);

        switch (unit.Kind)
        {
            case WorldUnitKind.Alien:
                canvas.Fill(x - 4, top + 2, 9, 5, ThreatEdge);
                canvas.Fill(x - 3, top + 1, 7, 5, 0xFF7A549C);
                canvas.Fill(x - 2, top, 5, 2, 0xFFC28CDC);
                canvas.Fill(x - 3, top + 3, 2, 2, 0xFFF0FFAF);
                canvas.Fill(x + 2, top + 3, 2, 2, 0xFFF0FFAF);
                canvas.Fill(x - 1, top + 6, 3, 2, AlienSignal);
                canvas.Set(x - 3, top + 8, signal);
                canvas.Set(x + 3, top + 8, signal);
                break;
            case WorldUnitKind.Drone:
                canvas.Fill(x - 6, top + 2, 13, 1, signal);
                canvas.Fill(x - 5, top + 3, 11, 3, ThreatEdge);
                canvas.Fill(x - 3, top + 3, 7, 3, 0xFFAC6085);
                canvas.Fill(x - 1, top + 4, 3, 1, 0xFFFFCF9A);
                break;
            case WorldUnitKind.Wildlife:
            case WorldUnitKind.Mammoth:
                int width = unit.Kind == WorldUnitKind.Mammoth ? 11 : 8;
                canvas.Fill(x - 4, top + 3, width, 5, 0xFF9A5746);
                canvas.Fill(x - 4, top + 4, width - 1, 2, 0xFFC1785A);
                canvas.Set(x + width - 6, top + 4, signal);
                canvas.Fill(x - 3, top + 8, 1, 2, ThreatEdge);
                canvas.Fill(x + 2, top + 8, 1, 2, ThreatEdge);
                if (unit.Kind == WorldUnitKind.Mammoth)
                    canvas.Set(x + width - 5, top + 7, 0xFFFFDDAB);
                break;
            case WorldUnitKind.ArmedCrew:
            case WorldUnitKind.Raider:
                uint uniform = unit.Kind == WorldUnitKind.ArmedCrew ? 0xFFBD6C75 : 0xFFBA8759;
                bool moving = unit.Action == WorldUnitAction.Moving;
                DrawResident(x - 2, y, unit.Id, unit.FacingRight,
                    (int)(elapsed.TotalMilliseconds / 115 + unit.Id) % 4,
                    activity: moving ? ResidentActivity.Running : ResidentActivity.Resting, uniform: uniform);
                canvas.Fill(x - 1, y + 1, 3, 1, ThreatEdge);
                if (unit.Action == WorldUnitAction.Attacking)
                    canvas.Fill(x + (unit.FacingRight ? 2 : -5), y + 3, 4, 1, 0xFFD7ADB3);
                break;
            case WorldUnitKind.SiegeRam:
                canvas.Fill(x - 6, y + 2, 13, 4, 0xFF9B6645);
                canvas.Fill(x - 4, y, 9, 2, 0xFFD09D5D);
                canvas.Fill(x + (unit.FacingRight ? 4 : -8), y + 3, 5, 2, 0xFFDDC39A);
                canvas.Fill(x - 4, y + 6, 2, 1, ThreatEdge);
                canvas.Fill(x + 3, y + 6, 2, 1, ThreatEdge);
                break;
            case WorldUnitKind.SteamEngine:
                canvas.Fill(x - 6, y + 2, 13, 5, 0xFF894D41);
                canvas.Fill(x - 3, y + 1, 7, 3, 0xFFC6734F);
                canvas.Fill(x + (unit.FacingRight ? 3 : -4), y - 1, 2, 3, ThreatEdge);
                canvas.Set(x + (unit.FacingRight ? 4 : -4), y - 3 - (int)(elapsed.TotalSeconds * 4) % 3, 0xFFC2A69D);
                canvas.Fill(x - 4, y + 6, 2, 2, ThreatEdge);
                canvas.Fill(x + 3, y + 6, 2, 2, ThreatEdge);
                break;
            default:
                canvas.Fill(x - 3, top + 1, 7, 8, ThreatEdge);
                canvas.Fill(x - 2, top + 1, 5, 5, unit.Kind == WorldUnitKind.Raider ? 0xFFA15A55 : 0xFF986379);
                canvas.Fill(x - 2, top + 3, 5, 1, signal);
                canvas.Set(x, top + 5, 0xFFFFD8AD);
                canvas.Set(x - 2, top + 8, signal);
                canvas.Set(x + 2, top + 8, signal);
                break;
        }
    }

    private void PaintImpact(int x, int y, uint color)
    {
        Halo(x, y, color, 4, 67);
        canvas.Set(x, y, color);
        canvas.Set(x - 2, y - 2, color);
        canvas.Set(x + 2, y - 3, color);
    }
}
