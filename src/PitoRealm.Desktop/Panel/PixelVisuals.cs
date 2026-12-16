using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

/// <summary>The shared accent brush. Every panel names it, so changing its colour recolours the whole app.</summary>
internal static class PanelPalette
{
    // One bright, warm accent per era, all dark-text safe: ember orange for the first eras through to future violet.
    // Every one stays saturated: a pale khaki read as dull green against the teal panels.
    private static readonly Color[] EraAccents =
    [
        Color.FromRgb(0xFF, 0xA9, 0x5C), Color.FromRgb(0xFF, 0xC8, 0x57), Color.FromRgb(0xFF, 0xB2, 0x4A),
        Color.FromRgb(0xFF, 0xCF, 0x5A), Color.FromRgb(0xFF, 0xA0, 0x72), Color.FromRgb(0xFF, 0xD2, 0x5E),
        Color.FromRgb(0xC9, 0xB2, 0xFF)
    ];

    /// <summary>Subject colours, in the order subjects were made. The Home chart and the Study pickers share them.</summary>
    public static readonly Color[] SubjectColors =
    [
        Color.FromRgb(0xFF, 0xC8, 0x6A), Color.FromRgb(0x7F, 0xC8, 0xF0), Color.FromRgb(0x9B, 0xD8, 0x8A),
        Color.FromRgb(0xF0, 0x8A, 0x9A), Color.FromRgb(0xC2, 0xA8, 0xFF), Color.FromRgb(0xF0, 0xA0, 0x60),
        Color.FromRgb(0x73, 0xDA, 0xD1), Color.FromRgb(0xE8, 0xD8, 0x9A)
    ];

    public static readonly Color NoSubject = Color.FromRgb(0x6E, 0x80, 0x86);

    public static Color Subject(int index) => index < 0 ? NoSubject : SubjectColors[index % SubjectColors.Length];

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
    /// <summary>Square right corners, for a tab that runs on into the page beside it.</summary>
    public static readonly DependencyProperty OpenRightProperty = DependencyProperty.Register(
        nameof(OpenRight), typeof(bool), typeof(PixelBox),
        new PropertyMetadata(false, (element, _) => ((PixelBox)element).Reclip()));

    public bool OpenRight
    {
        get => (bool)GetValue(OpenRightProperty);
        set => SetValue(OpenRightProperty, value);
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        Reclip();
    }

    private void Reclip() => Clip = Notched(ActualWidth, ActualHeight, OpenRight);

    internal static Geometry? Notched(double w, double h, bool openRight = false)
    {
        if (w < 10 || h < 10)
            return null;
        const double a = 2, b = 4;
        Point[] right = openRight
            ? [new(w, 0), new(w, h)]
            : [new(w - b, 0), new(w - b, a), new(w - a, a), new(w - a, b), new(w, b),
               new(w, h - b), new(w - a, h - b), new(w - a, h - a), new(w - b, h - a), new(w - b, h)];
        var points = new Point[] { new(b, 0) }.Concat(right).Concat(new Point[]
        {
            new(b, h), new(b, h - a), new(a, h - a), new(a, h - b), new(0, h - b), new(0, b), new(a, b), new(a, a), new(b, a)
        }).ToArray();
        var figure = new PathFigure(points[0], points.Skip(1).Select(point => (PathSegment)new LineSegment(point, false)), true);
        var geometry = new PathGeometry([figure]);
        geometry.Freeze();
        return geometry;
    }
}

/// <summary>A 10×10 pixel coin in its metal's colours, scaled to the element's size in whole pixels.</summary>
internal sealed class PixelCoin : FrameworkElement
{
    private static readonly string[] Rows =
    [
        "...rrrr...", ".rrhhffrr.", "rhhffffffr", "rhfmmmmfsr", "rhfmffffsr",
        "rhfmffffsr", "rhfmmmmfsr", "rfffffffsr", ".rrfsssrr.", "...rrrr..."
    ];

    public static readonly DependencyProperty MetalProperty = DependencyProperty.Register(
        nameof(Metal), typeof(Currency), typeof(PixelCoin),
        new FrameworkPropertyMetadata(Currency.Gold, FrameworkPropertyMetadataOptions.AffectsRender));

    public Currency Metal
    {
        get => (Currency)GetValue(MetalProperty);
        set => SetValue(MetalProperty, value);
    }

    public PixelCoin()
    {
        Width = Height = 30;
        SnapsToDevicePixels = true;
    }

    /// <summary>Rim, face, highlight, shade and crest for each metal.</summary>
    internal static (Color Rim, Color Face, Color Light, Color Shade, Color Crest) Colours(Currency metal) => metal switch
    {
        Currency.Gold => (Rgb(0x9A, 0x62, 0x10), Rgb(0xFF, 0xC8, 0x3D), Rgb(0xFF, 0xEE, 0xA0), Rgb(0xE0, 0x9A, 0x1E), Rgb(0xC9, 0x80, 0x18)),
        Currency.Silver => (Rgb(0x4E, 0x66, 0x74), Rgb(0xC3, 0xD7, 0xE2), Rgb(0xF2, 0xFA, 0xFF), Rgb(0x92, 0xAC, 0xBA), Rgb(0x7E, 0x98, 0xA8)),
        _ => (Rgb(0x7A, 0x3E, 0x22), Rgb(0xE5, 0x8E, 0x5C), Rgb(0xFF, 0xC2, 0x9A), Rgb(0xB8, 0x62, 0x38), Rgb(0xA4, 0x55, 0x2E))
    };

    public static Brush Face(Currency metal) => new SolidColorBrush(Colours(metal).Face);

    protected override void OnRender(DrawingContext context)
    {
        double size = Math.Max(1, Math.Floor(Math.Min(ActualWidth, ActualHeight) / 10));
        double left = Math.Floor((ActualWidth - size * 10) / 2), top = Math.Floor((ActualHeight - size * 10) / 2);
        var (rim, face, light, shade, crest) = Colours(Metal);
        var brushes = new Dictionary<char, Brush>
        {
            ['r'] = new SolidColorBrush(rim), ['f'] = new SolidColorBrush(face), ['h'] = new SolidColorBrush(light),
            ['s'] = new SolidColorBrush(shade), ['m'] = new SolidColorBrush(crest)
        };
        for (int y = 0; y < Rows.Length; y++)
            for (int x = 0; x < Rows[y].Length; x++)
                if (brushes.TryGetValue(Rows[y][x], out Brush? brush))
                    context.DrawRectangle(brush, null, new Rect(left + x * size, top + y * size, size, size));
    }

    private static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);
}

/// <summary>
/// The right edge of the sidebar: a lit rim, a course of offset bricks and a dark seam, two pixels a step.
/// </summary>
internal sealed class PixelWall : FrameworkElement
{
    private static readonly Brush Rim = Frozen(0x3B, 0x53, 0x59);
    private static readonly Brush Brick = Frozen(0x2A, 0x41, 0x4A);
    private static readonly Brush BrickLight = Frozen(0x3A, 0x55, 0x5E);
    private static readonly Brush Mortar = Frozen(0x10, 0x1C, 0x23);
    private static readonly Brush Seam = Frozen(0x0A, 0x13, 0x18);

    public PixelWall()
    {
        Width = 10;
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
    }

    protected override void OnRender(DrawingContext context)
    {
        double h = ActualHeight;
        context.DrawRectangle(Rim, null, new Rect(0, 0, 2, h));
        context.DrawRectangle(Mortar, null, new Rect(2, 0, 6, h));
        for (int row = 0; row * 8 < h; row++)
        {
            double y = row * 8;
            // Bricks alternate a full 6-wide course with two halves, so the joints step like a real wall.
            if (row % 2 == 0)
                Brick6(context, 2, y, 6);
            else
            {
                Brick6(context, 2, y, 2);
                Brick6(context, 5, y, 3);
            }
        }
        context.DrawRectangle(Seam, null, new Rect(8, 0, 2, h));
    }

    private static void Brick6(DrawingContext context, double x, double y, double width)
    {
        context.DrawRectangle(Brick, null, new Rect(x, y, width, 6));
        context.DrawRectangle(BrickLight, null, new Rect(x, y, width, 2));
    }

    private static Brush Frozen(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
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
        ["down"] = ["........", "........", "########", ".######.", "..####..", "...##...", "........", "........"],
        ["flame"] = ["...#....", "...##...", "..###.#.", ".#####..", ".##.###.", "##..####", "##...###", ".######."],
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
