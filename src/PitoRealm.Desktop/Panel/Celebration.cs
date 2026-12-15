using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

/// <summary>Short reward moments in the panels. Each lasts under two seconds, ignores the pointer and cleans up.</summary>
internal static class Celebration
{
    private static readonly string[] Coin = ["..####..", ".######.", "##.##.##", "##.##.##", "##.##.##", "##.##.##", ".######.", "..####.."];

    /// <summary>A pixel coin rises over <paramref name="host"/> with the reward beside it, and sparks fall away.</summary>
    public static void CoinBurst(Grid host, Coins reward)
    {
        if (reward == default || !Motion.Enabled)
            return;
        (Color rim, Color face, string name, long count) = reward.Gold > 0 ? (Color.FromRgb(0xB8, 0x86, 0x2C), Color.FromRgb(0xFF, 0xD4, 0x8F), "GOLD", reward.Gold)
            : reward.Silver > 0 ? (Color.FromRgb(0x6A, 0x88, 0x98), Color.FromRgb(0xC0, 0xDC, 0xE8), "SILVER", reward.Silver)
            : (Color.FromRgb(0x9A, 0x5A, 0x3A), Color.FromRgb(0xED, 0xAA, 0x82), "COPPER", reward.Copper);
        var layer = new Canvas { IsHitTestVisible = false, ClipToBounds = false };
        Grid.SetRowSpan(layer, Math.Max(1, host.RowDefinitions.Count));
        Grid.SetColumnSpan(layer, Math.Max(1, host.ColumnDefinitions.Count));
        AutomationProperties.SetName(layer, $"Earned {count} {name.ToLowerInvariant()}");
        host.Children.Add(layer);
        host.UpdateLayout();
        double cx = host.ActualWidth / 2, cy = Math.Max(40, host.ActualHeight / 2);

        var group = new StackPanel { Orientation = Orientation.Horizontal };
        group.Children.Add(Sprite(Coin, 4, rim, face));
        group.Children.Add(new TextBlock
        {
            Text = $"+{count} {name}", FontFamily = PanelPalette.PixelFont, FontSize = 22, Foreground = new SolidColorBrush(face),
            Margin = new Thickness(8, 2, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Color.FromRgb(0x14, 0x24, 0x2D), ShadowDepth = 2, BlurRadius = 0, Opacity = 1 }
        });
        group.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(group, cx - group.DesiredSize.Width / 2);
        Canvas.SetTop(group, cy);
        var rise = new TranslateTransform();
        group.RenderTransform = rise;
        layer.Children.Add(group);
        var steps = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1700) };
        // Stepped like a sprite: it climbs in whole jumps, then holds before blinking out.
        for (int frame = 0; frame <= 10; frame++)
            steps.KeyFrames.Add(new DiscreteDoubleKeyFrame(-frame * 5, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(frame * 60))));
        rise.BeginAnimation(TranslateTransform.YProperty, steps);
        var blink = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1700) };
        blink.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        for (int frame = 0; frame < 6; frame++)
            blink.KeyFrames.Add(new DiscreteDoubleKeyFrame(frame % 2 == 0 ? 0 : 1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1250 + frame * 75))));
        blink.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1700))));
        blink.Completed += (_, _) => host.Children.Remove(layer);
        group.BeginAnimation(UIElement.OpacityProperty, blink);

        var random = new Random();
        for (int i = 0; i < 10; i++)
        {
            var spark = new System.Windows.Shapes.Rectangle { Width = 4, Height = 4, Fill = new SolidColorBrush(i % 3 == 0 ? Colors.White : face) };
            Canvas.SetLeft(spark, cx);
            Canvas.SetTop(spark, cy + 12);
            var move = new TranslateTransform();
            spark.RenderTransform = move;
            layer.Children.Add(spark);
            double angle = random.NextDouble() * Math.PI * 2, distance = 40 + random.NextDouble() * 50;
            var duration = new Duration(TimeSpan.FromMilliseconds(700 + random.Next(300)));
            move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(Math.Cos(angle) * distance, duration) { EasingFunction = new QuadraticEase() });
            move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(Math.Sin(angle) * distance - 10, duration) { EasingFunction = new QuadraticEase() });
            spark.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0, duration) { BeginTime = TimeSpan.FromMilliseconds(200) });
        }
    }

    /// <summary>
    /// A full-window banner for a new era: what changed, a burst of pixels, and a button that dismisses it.
    /// Returns the layer so the caller can add it to its root grid.
    /// </summary>
    public static Grid EraBanner(Era from, Era to, IReadOnlyList<string> unlocks, Action explore)
    {
        var layer = new Grid { Background = new SolidColorBrush(Color.FromArgb(0xD8, 0x0C, 0x14, 0x1A)) };
        AutomationProperties.SetName(layer, $"New era: {WorldRules.For(to).Name}");
        Color accent = PanelPalette.For(to);
        var sparks = new Canvas { IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        layer.Children.Add(sparks);
        var card = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 620 };
        card.Children.Add(new TextBlock
        {
            Text = "A NEW ERA BEGINS", FontFamily = PanelPalette.PixelFont, FontSize = 17, TextAlignment = TextAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(0xB0, 0xC7, 0xC5))
        });
        var banner = new PixelBox
        {
            Background = new SolidColorBrush(accent), Padding = new Thickness(26, 14, 26, 18), Margin = new Thickness(0, 10, 0, 14),
            Child = new TextBlock
            {
                Text = $"{WorldRules.For(from).Name.ToUpperInvariant()} → {WorldRules.For(to).Name.ToUpperInvariant()}",
                FontFamily = PanelPalette.PixelFont, FontSize = 38, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Color.FromRgb(0x1B, 0x16, 0x30))
            }
        };
        card.Children.Add(banner);
        var list = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 16) };
        foreach (string unlock in unlocks)
            list.Children.Add(new TextBlock
            {
                Text = "★ " + unlock, Margin = new Thickness(10, 0, 10, 6), FontSize = 15, Foreground = new SolidColorBrush(Color.FromRgb(0xEC, 0xF0, 0xE8))
            });
        card.Children.Add(list);
        var button = new Button
        {
            Content = "Explore the new era", HorizontalAlignment = HorizontalAlignment.Center, MinHeight = 46, FontSize = 18,
            Padding = new Thickness(24, 6, 24, 9), Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xD4, 0x8F)),
            Foreground = new SolidColorBrush(Color.FromRgb(0x22, 0x1E, 0x18))
        };
        button.Click += (_, _) => explore();
        card.Children.Add(button);
        layer.Children.Add(card);
        layer.Loaded += (_, _) =>
        {
            button.Focus();
            if (!Motion.Enabled)
                return;
            var grow = new ScaleTransform(0.4, 0.4);
            banner.RenderTransformOrigin = new Point(0.5, 0.5);
            banner.RenderTransform = grow;
            var pop = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(420) };
            foreach (var (time, value) in new[] { (0, 0.4), (60, 0.55), (120, 0.7), (180, 0.85), (240, 1.0), (300, 1.08), (360, 1.04), (420, 1.0) })
                pop.KeyFrames.Add(new DiscreteDoubleKeyFrame(value, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(time))));
            grow.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            grow.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
            layer.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(250)));
            var random = new Random();
            Color[] colors = [accent, Color.FromRgb(0xFF, 0xD4, 0x8F), Color.FromRgb(0x8A, 0xCC, 0xF8), Color.FromRgb(0x8F, 0xD1, 0xA8)];
            for (int i = 0; i < 28; i++)
            {
                var spark = new System.Windows.Shapes.Rectangle { Width = 8, Height = 8, Fill = new SolidColorBrush(colors[i % colors.Length]) };
                var move = new TranslateTransform();
                spark.RenderTransform = move;
                sparks.Children.Add(spark);
                double angle = random.NextDouble() * Math.PI * 2, distance = 180 + random.NextDouble() * 220;
                var duration = new Duration(TimeSpan.FromMilliseconds(1100 + random.Next(500)));
                var begin = TimeSpan.FromMilliseconds(200);
                move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, Math.Cos(angle) * distance, duration) { BeginTime = begin, EasingFunction = new CubicEase() });
                move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, Math.Sin(angle) * distance * 0.6, duration) { BeginTime = begin, EasingFunction = new CubicEase() });
                spark.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0, duration) { BeginTime = begin });
            }
        };
        return layer;
    }

    private static Image Sprite(string[] rows, int scale, Color rim, Color face)
    {
        var drawing = new DrawingGroup();
        using (DrawingContext context = drawing.Open())
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == '#')
                        context.DrawRectangle(new SolidColorBrush(y is 0 or 7 || x is 0 or 7 ? rim : face), null, new Rect(x, y, 1, 1));
        var image = new Image { Source = new DrawingImage(drawing), Width = rows[0].Length * scale, Height = rows.Length * scale };
        RenderOptions.SetEdgeMode(image, EdgeMode.Aliased);
        return image;
    }
}
