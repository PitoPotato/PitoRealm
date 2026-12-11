using System.Globalization;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Scene;

internal enum StreetControl { Wallet, City, Study, MiniStudy, Settings }

/// <summary>Shared geometry for painting the strip's controls and routing desktop clicks.</summary>
internal sealed class StreetHud
{
    private const int Bottom = CityPainter.Height;
    private const int ControlTop = 32;
    private const int Gap = 3;
    private const int MenuWidth = 28;
    private const int StudyWidth = 49;
    private const int MiniWidth = 28;
    private const int SettingsWidth = 30;
    private readonly string[] counts;
    private static readonly string[] Coin = [".###.", "#...#", "#.#.#", "#...#", ".###."];
    private static readonly string[] Watch = [".###.", "#.#.#", "#.###", "#...#", ".###."];
    private static readonly string[] Gear = [".#.#.", "##.##", "#...#", "##.##", ".#.#."];
    private static readonly uint[] CoinColors = [0xFFEDAA82, 0xFFC0DCE8, 0xFFFFD48F];
    private readonly int wallet;
    private readonly int city;
    private readonly int study;
    private readonly int mini;
    private readonly int settings;
    private readonly int right;

    public StreetHud(int width, Coins coins)
    {
        counts = [Count(coins.Copper), Count(coins.Silver), Count(coins.Gold)];
        right = width - Gap;
        settings = right - SettingsWidth;
        mini = settings - Gap - MiniWidth;
        study = mini - Gap - StudyWidth;
        city = study - Gap - MenuWidth;
        wallet = city - Gap - (counts.Sum(count => PixelCanvas.TextWidth(count) + 11) + 1);
    }

    public StreetControl? Hit(int x, int y)
    {
        if (x >= wallet && x < city - Gap && y >= 34 && y < Bottom)
            return StreetControl.Wallet;
        if (y < ControlTop || y >= Bottom)
            return null;
        if (x >= settings && x < right)
            return StreetControl.Settings;
        if (x >= mini && x < settings - Gap)
            return StreetControl.MiniStudy;
        if (x >= study && x < mini - Gap)
            return StreetControl.Study;
        return x >= city && x < city + MenuWidth ? StreetControl.City : null;
    }

    public void Paint(PixelCanvas canvas, CitySnapshot state, StreetControl? hover = null,
        StreetControl? pressed = null, bool cityOpen = false)
    {
        if (state.World is { } world)
        {
            string population = $"POP {world.Population}/{world.ResidentCapacity}";
            if (166 + PixelCanvas.TextWidth(population) < wallet - Gap)
                canvas.Text(166, 35, population, world.Population > world.ResidentCapacity ? 0xFFFFAC92 : 0xFFB9D6D1);
        }
        if (hover == StreetControl.Wallet)
            canvas.Fill(wallet, 34, city - Gap - wallet, 6, pressed == hover ? 0xFF405C5D : 0xFF2B444A);
        canvas.Set(wallet + 1, 37, 0xFF658283);
        int x = wallet + 5;
        for (int i = 0; i < counts.Length; i++)
        {
            PaintGlyph(canvas, x, 35, Coin, CoinColors[i]);
            x += 7 + canvas.Text(x + 7, 35, counts[i], CoinColors[i]) + 4;
        }

        uint MenuFill(StreetControl control, uint background) =>
            pressed == control ? 0xFF597478 : hover == control ? 0xFF3A575D : background;
        canvas.Fill(city, ControlTop, MenuWidth, Bottom - ControlTop, MenuFill(StreetControl.City,
            cityOpen ? 0xFF365253 : 0xFF25393F));
        canvas.Text(city + (MenuWidth - PixelCanvas.TextWidth("CITY")) / 2, 34, "CITY", 0xFFE3ECE5);

        FocusView? focus = state.ActiveFocus;
        canvas.Fill(study, ControlTop, StudyWidth, Bottom - ControlTop,
            MenuFill(StreetControl.Study, focus is null ? 0xFF514331 : 0xFF3A4C47));
        uint ink = focus?.GuardPaused == true ? 0xFFFFAC92 : 0xFFFFD48F;
        string label = focus is null ? "STUDY" : Clock(focus.ClockMilliseconds, focus.GuardPaused);
        int start = study + Math.Max(2, (StudyWidth - PixelCanvas.TextWidth(label) - 7) / 2);
        PaintGlyph(canvas, start, 34, Watch, ink);
        canvas.Text(start + 7, 34, label, ink);

        canvas.Fill(mini, ControlTop, MiniWidth, Bottom - ControlTop, MenuFill(StreetControl.MiniStudy, 0xFF514331));
        canvas.Text(mini + (MiniWidth - PixelCanvas.TextWidth("MINI")) / 2, 34, "MINI", 0xFFFFD48F);
        canvas.Fill(settings, ControlTop, SettingsWidth, Bottom - ControlTop, MenuFill(StreetControl.Settings, 0xFF25393F));
        PaintGlyph(canvas, settings + 5, 34, Gear, 0xFFB9D6D1);
        canvas.Text(settings + 12, 34, "SET", 0xFFE3ECE5);
    }

    private static string Count(long value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Clock(long milliseconds, bool paused)
    {
        long seconds = Math.Max(0, milliseconds / 1000);
        string value = seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
            : $"{seconds / 60:00}:{seconds % 60:00}";
        return paused && seconds < 3600 ? $"P {value}" : value;
    }

    private static void PaintGlyph(PixelCanvas canvas, int x, int y, string[] glyph, uint color)
    {
        for (int row = 0; row < glyph.Length; row++)
            for (int column = 0; column < glyph[row].Length; column++)
                if (glyph[row][column] == '#')
                    canvas.Set(x + column, y + row, color);
    }
}
