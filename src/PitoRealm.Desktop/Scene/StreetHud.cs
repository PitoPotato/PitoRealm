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
    private readonly PixelCanvas overlay;
    private (int? Population, int? Capacity, long? Seconds, bool Paused, StreetControl? Hover, StreetControl? Pressed, bool Open)? painted;
    private int populationRight;

    public StreetHud(int width, Coins coins)
    {
        overlay = new PixelCanvas(width, Bottom - ControlTop);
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
        FocusView? focus = state.ActiveFocus;
        var key = (state.World?.Population, state.World?.ResidentCapacity,
            focus is null ? (long?)null : DisplayClock(focus) / 1000, Paused(focus), hover, pressed, cityOpen);
        if (painted != key)
        {
            painted = key;
            overlay.Clear();
            Draw(overlay, state, hover, pressed, cityOpen);
        }
        for (int row = 0; row < overlay.Height; row++)
        {
            CopyPixels(row, 166, populationRight);
            CopyPixels(row, Math.Max(0, wallet), right);
        }

        void CopyPixels(int row, int left, int end)
        {
            Span<uint> source = overlay.Pixels.AsSpan(row * overlay.Width, overlay.Width);
            Span<uint> destination = canvas.Pixels.AsSpan((row + ControlTop) * canvas.Width, canvas.Width);
            for (int column = left; column < end; column++)
                if (source[column] != 0)
                    destination[column] = source[column];
        }
    }

    private void Draw(PixelCanvas canvas, CitySnapshot state, StreetControl? hover, StreetControl? pressed, bool cityOpen)
    {
        const int textRow = 35 - ControlTop;
        const int buttonRow = 34 - ControlTop;
        populationRight = 166;
        // Population shows only when residents outnumber homes; the Home page and City tab carry the full count.
        if (state.World is { } world && world.Population > world.ResidentCapacity)
        {
            string population = $"POP {world.Population}/{world.ResidentCapacity}";
            int end = 166 + PixelCanvas.TextWidth(population);
            if (end < wallet - Gap)
            {
                canvas.Text(166, textRow, population, 0xFFFFAC92);
                populationRight = end;
            }
        }
        if (hover == StreetControl.Wallet)
            canvas.Fill(wallet, buttonRow, city - Gap - wallet, 6, pressed == hover ? 0xFF405C5D : 0xFF2B444A);
        canvas.Set(wallet + 1, 37 - ControlTop, 0xFF658283);
        int x = wallet + 5;
        for (int i = 0; i < counts.Length; i++)
        {
            PaintGlyph(canvas, x, textRow, Coin, CoinColors[i]);
            x += 7 + canvas.Text(x + 7, textRow, counts[i], CoinColors[i]) + 4;
        }

        uint MenuFill(StreetControl control, uint background) =>
            pressed == control ? 0xFF597478 : hover == control ? 0xFF3A575D : background;
        canvas.Fill(city, 0, MenuWidth, Bottom - ControlTop, MenuFill(StreetControl.City,
            cityOpen ? 0xFF365253 : 0xFF25393F));
        canvas.Text(city + (MenuWidth - PixelCanvas.TextWidth("CITY")) / 2, buttonRow, "CITY", 0xFFE3ECE5);

        FocusView? focus = state.ActiveFocus;
        canvas.Fill(study, 0, StudyWidth, Bottom - ControlTop,
            MenuFill(StreetControl.Study, focus is null ? 0xFF514331 : 0xFF3A4C47));
        bool paused = Paused(focus);
        uint ink = paused ? 0xFFFFAC92 : 0xFFFFD48F;
        string label = focus is null ? "STUDY" : Clock(DisplayClock(focus), paused);
        int start = study + Math.Max(2, (StudyWidth - PixelCanvas.TextWidth(label) - 7) / 2);
        PaintGlyph(canvas, start, buttonRow, Watch, ink);
        canvas.Text(start + 7, buttonRow, label, ink);

        canvas.Fill(mini, 0, MiniWidth, Bottom - ControlTop, MenuFill(StreetControl.MiniStudy, 0xFF514331));
        canvas.Text(mini + (MiniWidth - PixelCanvas.TextWidth("MINI")) / 2, buttonRow, "MINI", 0xFFFFD48F);
        canvas.Fill(settings, 0, SettingsWidth, Bottom - ControlTop, MenuFill(StreetControl.Settings, 0xFF25393F));
        PaintGlyph(canvas, settings + 5, buttonRow, Gear, 0xFFB9D6D1);
        canvas.Text(settings + 12, buttonRow, "SET", 0xFFE3ECE5);
    }

    private static string Count(long value) => value.ToString(CultureInfo.InvariantCulture);

    private static long DisplayClock(FocusView focus) => focus.StudyBreak is { IsResting: true } rest
        ? rest.RemainingMilliseconds : focus.ClockMilliseconds;

    private static bool Paused(FocusView? focus) => focus?.GuardPaused == true || focus?.StudyBreak?.PausesStudy == true;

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
