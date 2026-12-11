namespace PitoRealm.Desktop.Scene;

internal sealed partial class CityPainter
{
    private static readonly string[] RobotHull = ["..#####..", ".#######.", "#########", ".#######.", "..#...#.."];
    private static readonly string[] ImpactFlash = ["..#.#..", "#..#..#", ".#####.", "..###..", ".#####.", "#..#..#", "..#.#.."];
    private RaidEffect? raidEffect;

    private static void PaintRaidEffect(PixelCanvas canvas, RaidEffect effect, TimeSpan elapsed)
    {
        int x = Math.Clamp(effect.X, 5, canvas.Width - 6);
        switch (effect.Stage)
        {
            case DemoRaidStage.Approach:
                int hover = (int)Math.Round(Math.Sin(elapsed.TotalSeconds * 2) * 5);
                int robotX = Math.Clamp(x + hover - 4, 1, canvas.Width - 10);
                int robotY = Math.Max(2, effect.Roof - 7);
                Shape(canvas, robotX, robotY, RobotHull, 0xFF554757);
                canvas.Fill(robotX + 2, robotY + 1, 5, 1, 0xFFB78C93);
                canvas.Fill(robotX + 2, robotY + 2, 5, 1, 0xFFFD905F);
                canvas.Set(robotX + 4, robotY + 2, 0xFFFFE0A5);
                break;

            case DemoRaidStage.Impact:
                int offset = (int)(elapsed.TotalMilliseconds / 220) % 2;
                Shape(canvas, x - 3, Math.Max(1, effect.Roof - 3 - offset), ImpactFlash, 0xFFFFA364);
                canvas.Set(x, Math.Max(1, effect.Roof - offset), 0xFFFFE3B5);
                break;

            case DemoRaidStage.Damage:
                int smoke = Math.Max(1, effect.Roof - 4);
                canvas.Fill(x, smoke, 2, 2, 0xFFA28A86);
                canvas.Fill(x - 1, smoke + 2, 2, 2, 0xFF735F61);
                break;
        }
    }

    private sealed record RaidEffect(int X, int Roof, DemoRaidStage Stage);
}
