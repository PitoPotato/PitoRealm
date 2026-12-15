using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

/// <summary>
/// Short moments on the street itself: scaffolding around a building that just went up, and a coin that rises
/// when a study session pays. Both start only on a change seen after the first paint, so opening the app is quiet.
/// </summary>
internal sealed partial class CityPainter
{
    internal static readonly TimeSpan ScaffoldTime = TimeSpan.FromSeconds(2.6);
    internal static readonly TimeSpan CoinTime = TimeSpan.FromSeconds(2.4);
    private const uint Pole = 0xFFC89A5A;
    private const uint Plank = 0xFF8A6A3A;
    private const uint Dust = 0xC0E8D8C0;
    private static readonly string[] CoinShape = ["..###..", ".#####.", "##.#.##", "##.#.##", "##.#.##", ".#####.", "..###.."];
    private HashSet<string>? knownBuildings;
    private readonly List<Scaffold> scaffolds = [];
    private string? seenFocus;
    private bool focusSeen;
    private CoinRise? coinRise;

    private sealed record Scaffold(int Left, int Width, TimeSpan Start);
    private sealed record CoinRise(Coins Reward, TimeSpan Start);

    private bool HasCelebration => scaffolds.Count > 0 || coinRise is not null;

    /// <summary>Records which buildings stand; any that are new since the last scenery get scaffolding.</summary>
    private void NoteBuildings(DistrictView district, WorldStreet street, TimeSpan at)
    {
        var current = new HashSet<string>(district.Buildings.Where(building => building.Lot is not null).Select(building => building.Id),
            StringComparer.Ordinal);
        if (knownBuildings is not null && at > TimeSpan.Zero)
            foreach (BuildingView building in district.Buildings)
                if (building.Lot is { } lot && !knownBuildings.Contains(building.Id))
                    scaffolds.Add(new(street.Left + lot * street.Pitch, Math.Max(3, street.Pitch * building.Lots - 1), at));
        knownBuildings = current;
    }

    /// <summary>Starts a rising coin when a newly finished session earned coins.</summary>
    private void NoteFocus(CitySnapshot city, TimeSpan at)
    {
        if (city.LastFocus is not { Status: FocusStatus.Completed } last || last.Id == seenFocus)
        {
            focusSeen = true;
            return;
        }
        seenFocus = last.Id;
        if (focusSeen && at > TimeSpan.Zero && last.RewardCoins != default)
            coinRise = new(last.RewardCoins, at);
        focusSeen = true;
    }

    private void PaintCelebrations(TimeSpan elapsed)
    {
        for (int i = scaffolds.Count - 1; i >= 0; i--)
        {
            Scaffold scaffold = scaffolds[i];
            TimeSpan age = elapsed - scaffold.Start;
            if (age >= ScaffoldTime || age < TimeSpan.Zero)
            {
                scaffolds.RemoveAt(i);
                continue;
            }
            PaintScaffold(scaffold, age);
        }
        if (coinRise is { } coin)
        {
            TimeSpan age = elapsed - coin.Start;
            if (age >= CoinTime || age < TimeSpan.Zero)
                coinRise = null;
            else
                PaintCoin(coin.Reward, age.TotalMilliseconds / CoinTime.TotalMilliseconds);
        }
    }

    private void PaintScaffold(Scaffold scaffold, TimeSpan age)
    {
        double progress = age.TotalMilliseconds / ScaffoldTime.TotalMilliseconds;
        // Poles go up in the first third, stay while the building settles, then come down from the top.
        int height = 20;
        int shown = progress < 0.3 ? (int)(height * progress / 0.3) : progress > 0.8 ? (int)(height * (1 - progress) / 0.2) : height;
        int top = WorldGround - shown;
        int left = scaffold.Left - 1, right = scaffold.Left + scaffold.Width;
        for (int x = left; x <= right; x += Math.Max(3, (right - left) / 3))
            canvas.Fill(x, top, 1, shown, Pole);
        canvas.Fill(right, top, 1, shown, Pole);
        for (int y = WorldGround - 4; y >= top; y -= 5)
            canvas.Fill(left, y, right - left + 1, 1, Plank);
        if (progress < 0.35)
            for (int puff = 0; puff < 4; puff++)
                canvas.Set(left + puff * (right - left) / 3, WorldGround - 1 - (int)(progress * 8) % 3, Dust);
    }

    private void PaintCoin(Coins reward, double progress)
    {
        // The coin's colour names the metal, as on the HUD; the strip font only needs digits and a plus.
        (uint rim, uint face, long count) = reward.Gold > 0 ? (0xFFB8862Cu, 0xFFFFD48Fu, reward.Gold)
            : reward.Silver > 0 ? (0xFF6A8898u, 0xFFC0DCE8u, reward.Silver)
            : (0xFF9A5A3Au, 0xFFEDAA82u, reward.Copper);
        int center = canvas.Width / 2;
        int y = 24 - (int)(Math.Min(1, progress / 0.6) * 18);
        // The last quarter blinks out instead of fading: pixels are either drawn or not.
        if (progress > 0.75 && (int)(progress * 40) % 2 == 0)
            return;
        string label = $"+{count}";
        // A dark plate like the HUD's keeps the coin readable over any sky.
        canvas.Fill(center - 5, y - 1, PixelCanvas.TextWidth(label) + 14, 9, 0xFF14242D);
        for (int row = 0; row < CoinShape.Length; row++)
            for (int column = 0; column < CoinShape[row].Length; column++)
                if (CoinShape[row][column] != '.')
                    canvas.Set(center - 3 + column, y + row, row is 0 or 6 || column is 0 or 6 ? rim : face);
        canvas.Text(center + 6, y + 1, label, face);
        if (progress < 0.6)
        {
            int spark = (int)(progress * 30) % 4;
            canvas.Set(center - 6 + spark, y + 8, face);
            canvas.Set(center + 5 - spark, y + 10, face);
        }
    }
}
