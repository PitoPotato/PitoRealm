using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

/// <summary>
/// Trouble drawn into the street, so it reads without the status labels: a blackout dims the whole scene,
/// hungry food buildings show an empty crate, and an incident raises a red flag at the end of the street and
/// reddens the sky.
/// </summary>
internal sealed partial class CityPainter
{
    private const uint FlagRed = 0xFFE04A3A;
    private const uint FlagLight = 0xFFFF7A6A;
    private const uint CrateBrown = 0xFFA87A4A;
    private static readonly string[] EmptyCrate = ["#####", "#x.x#", "#.x.#", "#x.x#", "#####"];

    /// <summary>Darkens the street, walkers and all, while the city has no power.</summary>
    private void DimForBlackout(DistrictView district)
    {
        if (!district.HasPower)
            canvas.Transform(0, 0, canvas.Width, WorldGround, pixel => Rgba.Shade(pixel, 0.5));
    }

    private void PaintSignals(WorldView world, TimeSpan elapsed)
    {
        long tick = elapsed.Ticks / StreetTick;
        if (world.Population > 0 && world.Food.HoursLeft is { } hours && hours < 24)
            foreach (Site site in movingSites)
                if (site.Profile.Art is BuildingArt.Farm or BuildingArt.Pantry && tick / 5 % 2 == 0)
                    PaintEmptyCrate(site.Left + site.Available / 2 - 2, 3);
        if (world.Event is { Drill: false })
        {
            // A warm wash over the top of the sky, then a flag that flaps every few frames.
            canvas.Transform(0, 0, canvas.Width, 8, pixel => Rgba.Over(0x40E04A3A, pixel));
            WorldStreet street = Street(canvas.Width, world);
            int pole = Math.Min(canvas.Width - 8, street.Left + world.OwnedPlots * street.Pitch + 2);
            canvas.Fill(pole, WorldGround - 16, 1, 16, 0xFFCCCCCC);
            bool flap = tick / 3 % 2 == 0;
            for (int row = 0; row < 5; row++)
            {
                int length = flap ? 7 - row % 2 : 6 + row % 2;
                canvas.Fill(pole + 1, WorldGround - 16 + row, length, 1, row == 1 ? FlagLight : FlagRed);
            }
        }
    }

    private void PaintEmptyCrate(int x, int y)
    {
        for (int row = 0; row < EmptyCrate.Length; row++)
            for (int column = 0; column < EmptyCrate[row].Length; column++)
                switch (EmptyCrate[row][column])
                {
                    case '#': canvas.Set(x + column, y + row, CrateBrown); break;
                    case 'x': canvas.Set(x + column, y + row, FlagRed); break;
                }
    }
}
