using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

/// <summary>The shared accent brush. Every panel names it, so changing its colour recolours the whole app.</summary>
internal static class PanelPalette
{
    // One light accent per era, all dark-text safe: earth orange for the first eras through to future violet.
    private static readonly Color[] EraAccents =
    [
        Color.FromRgb(0xE3, 0x9B, 0x5B), Color.FromRgb(0xD4, 0xC6, 0x9A), Color.FromRgb(0xE3, 0xA6, 0x5A),
        Color.FromRgb(0xD9, 0xB5, 0x6A), Color.FromRgb(0xE5, 0x9A, 0x78), Color.FromRgb(0xFF, 0xD4, 0x8F),
        Color.FromRgb(0xC2, 0xA8, 0xFF)
    ];

    public static SolidColorBrush Accent { get; } = new(EraAccents[(int)Era.Modern]);

    public static FontFamily PixelFont { get; } =
        new(new Uri("pack://application:,,,/PitoRealm.Desktop;component/Assets/Fonts/"), "./#Pixelify Sans");

    public static Color For(Era era) => EraAccents[Math.Clamp((int)era, 0, EraAccents.Length - 1)];

    /// <summary>Moves the accent to the era's colour. Only the thread that owns the panels may call it.</summary>
    public static void SetEra(Era era)
    {
        if (!Accent.CheckAccess())
            return;
        Color target = For(era);
        if (Accent.Color == target && !Accent.HasAnimatedProperties)
            return;
        if (Motion.Enabled)
            Accent.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(target, TimeSpan.FromMilliseconds(400)));
        else
            Accent.BeginAnimation(SolidColorBrush.ColorProperty, null);
        Accent.Color = target;
    }
}

/// <summary>Whether to animate: follows Windows' "Animation effects" setting.</summary>
internal static class Motion
{
    public static bool Enabled => SystemParameters.ClientAreaAnimation;

    /// <summary>Set on a TabControl so each newly chosen page slides in 12 px from the right and fades up.</summary>
    public static readonly DependencyProperty SlidePagesProperty = DependencyProperty.RegisterAttached(
        "SlidePages", typeof(bool), typeof(Motion), new PropertyMetadata(false, OnSlidePagesChanged));

    public static bool GetSlidePages(DependencyObject element) => (bool)element.GetValue(SlidePagesProperty);
    public static void SetSlidePages(DependencyObject element, bool value) => element.SetValue(SlidePagesProperty, value);

    private static void OnSlidePagesChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not System.Windows.Controls.TabControl tabs)
            return;
        tabs.SelectionChanged -= OnSelectionChanged;
        if (e.NewValue is true)
            tabs.SelectionChanged += OnSelectionChanged;
    }

    private static void OnSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.OriginalSource, sender) || sender is not System.Windows.Controls.TabControl tabs ||
            !tabs.IsLoaded || !Enabled ||
            tabs.Template?.FindName("PART_SelectedContentHost", tabs) is not FrameworkElement host)
            return;
        var shift = host.RenderTransform as TranslateTransform ?? new TranslateTransform();
        host.RenderTransform = shift;
        var duration = new Duration(TimeSpan.FromMilliseconds(180));
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        shift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(12, 0, duration) { EasingFunction = ease });
        host.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, duration));
    }

    /// <summary>A quick 1.0 → 1.18 → 1.0 pop, for a number that just changed.</summary>
    public static void Bump(UIElement element)
    {
        if (!Enabled)
            return;
        var scale = new ScaleTransform();
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        element.RenderTransform = scale;
        var pop = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(260) };
        pop.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        pop.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.18, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(60))));
        pop.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.09, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(160))));
        pop.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(260))));
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
    }
}

/// <summary>A border whose corners step in by two pixels twice, like a pixel-art window frame.</summary>
internal sealed class PixelBox : System.Windows.Controls.Border
{
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        Clip = Notched(ActualWidth, ActualHeight);
    }

    internal static Geometry? Notched(double w, double h)
    {
        if (w < 10 || h < 10)
            return null;
        const double a = 2, b = 4;
        var points = new Point[]
        {
            new(b, 0), new(w - b, 0), new(w - b, a), new(w - a, a), new(w - a, b), new(w, b),
            new(w, h - b), new(w - a, h - b), new(w - a, h - a), new(w - b, h - a), new(w - b, h), new(b, h),
            new(b, h - a), new(a, h - a), new(a, h - b), new(0, h - b), new(0, b), new(a, b), new(a, a), new(b, a)
        };
        var figure = new PathFigure(points[0], points.Skip(1).Select(point => (PathSegment)new LineSegment(point, false)), true);
        var geometry = new PathGeometry([figure]);
        geometry.Freeze();
        return geometry;
    }
}

/// <summary>An 8×8 pixel icon drawn in the inherited text colour. Kind is a name or the Segoe glyph it replaces.</summary>
internal sealed class PixelGlyph : FrameworkElement
{
    private static readonly Dictionary<string, string[]> Icons = new(StringComparer.Ordinal)
    {
        ["home"] = ["...##...", "..####..", ".######.", "########", ".#....#.", ".#.##.#.", ".#.##.#.", ".######."],
        ["city"] = ["......##", "......##", "..##..##", "..##..##", "####..##", "####.###", "########", "########"],
        ["study"] = ["..####..", ".#....#.", "#..#...#", "#..#...#", "#..###.#", "#......#", ".#....#.", "..####.."],
        ["coin"] = ["..####..", ".#....#.", "#..##..#", "#.#..#.#", "#.#..#.#", "#..##..#", ".#....#.", "..####.."],
        ["bolt"] = ["....##..", "...##...", "..##....", ".######.", "....##..", "...##...", "..##....", ".##....."],
        ["food"] = ["...#.#..", "..#.#...", "..####..", ".######.", "########", "########", ".######.", "..####.."],
        ["shield"] = ["########", "#......#", "#.####.#", "#.####.#", "#.####.#", ".#.##.#.", "..#..#..", "...##..."],
        ["gear"] = ["...##...", ".#.##.#.", "..####..", "###..###", "###..###", "..####..", ".#.##.#.", "...##..."],
        ["flag"] = ["#.......", "#####...", "######..", "#####...", "#.......", "#.......", "#.......", "#......."],
        ["people"] = ["..##....", "..##..##", ".####.##", "..##.###", "..##..##", ".#..#.#.", ".#..#.#.", "........"],
        ["era"] = ["########", ".#....#.", "..#..#..", "...##...", "...##...", "..#..#..", ".#.##.#.", "########"],
        ["star"] = ["...##...", "...##...", "########", ".######.", "..####..", ".##..##.", "##....##", "........"]
    };

    private static readonly Dictionary<string, string> Glyphs = new(StringComparer.Ordinal)
    {
        ["\uE80F"] = "home", ["\uE913"] = "city", ["\uE823"] = "study", ["\uE716"] = "people", ["\uE7E8"] = "bolt",
        ["\uE81C"] = "era", ["\uE7BA"] = "flag", ["\uE8C7"] = "coin", ["\uE713"] = "gear"
    };

    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(nameof(Kind), typeof(string),
        typeof(PixelGlyph), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(PixelGlyph),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public PixelGlyph()
    {
        Width = Height = 16;
        SnapsToDevicePixels = true;
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
    }

    public string Kind
    {
        get => (string)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    internal static bool Knows(string kind) => Icons.ContainsKey(Glyphs.GetValueOrDefault(kind, kind));

    protected override void OnRender(DrawingContext context)
    {
        if (!Icons.TryGetValue(Glyphs.GetValueOrDefault(Kind, Kind), out string[]? rows))
            return;
        double cell = Math.Floor(Math.Min(ActualWidth, ActualHeight) / 8);
        if (cell < 1)
            return;
        double left = Math.Floor((ActualWidth - cell * 8) / 2), top = Math.Floor((ActualHeight - cell * 8) / 2);
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                if (rows[y][x] == '#')
                    context.DrawRectangle(Foreground, null, new Rect(left + x * cell, top + y * cell, cell, cell));
    }
}

/// <summary>A progress bar split into blocks, like a health bar. Value runs from 0 to 1.</summary>
internal sealed class SegmentBar : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double),
        typeof(SegmentBar), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SegmentsProperty = DependencyProperty.Register(nameof(Segments), typeof(int),
        typeof(SegmentBar), new FrameworkPropertyMetadata(10, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public int Segments
    {
        get => (int)GetValue(SegmentsProperty);
        set => SetValue(SegmentsProperty, value);
    }

    protected override void OnRender(DrawingContext context)
    {
        int count = Math.Max(1, Segments);
        const double gap = 3;
        double width = (ActualWidth - gap * (count - 1)) / count;
        if (width <= 0)
            return;
        int filled = (int)Math.Round(Math.Clamp(Value, 0, 1) * count);
        Brush empty = new SolidColorBrush(Color.FromRgb(0x25, 0x3B, 0x43));
        for (int i = 0; i < count; i++)
            context.DrawRectangle(i < filled ? PanelPalette.Accent : empty, null,
                new Rect(Math.Round(i * (width + gap)), 0, Math.Round(width), ActualHeight));
    }
}
