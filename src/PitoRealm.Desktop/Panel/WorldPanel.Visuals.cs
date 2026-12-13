using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class WorldPanel
{
    private static readonly FontFamily SymbolFont = new("Segoe MDL2 Assets");
    private readonly Dictionary<string, BitmapSource> residentPortraits = new(StringComparer.Ordinal);

    private BitmapSource ResidentPortraitSource(string kind)
    {
        if (residentPortraits.TryGetValue(kind, out BitmapSource? cached))
            return cached;
        PixelCanvas pixels = CityPainter.ResidentPortrait(kind);
        BitmapSource source = BitmapSource.Create(pixels.Width, pixels.Height, 96, 96, PixelFormats.Bgra32, null,
            pixels.Pixels, pixels.Width * sizeof(uint));
        source.Freeze();
        residentPortraits.Add(kind, source);
        return source;
    }

    private DockPanel ResidentBadge(ResidentKind kind, string caption)
    {
        var row = new DockPanel();
        var portrait = new Image { Source = ResidentPortraitSource(kind.Id), Width = 34, Height = 30, Margin = new Thickness(0, 0, 6, 0) };
        RenderOptions.SetBitmapScalingMode(portrait, BitmapScalingMode.NearestNeighbor);
        row.Children.Add(portrait);
        var description = Label(caption, "#ECF0E8");
        description.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(description);
        return row;
    }

    private TextBlock Icon(string symbol, string? color = null, double size = 13) => new CityGlyph
    {
        Text = symbol, FontFamily = SymbolFont, Foreground = Brush(color ?? "#B6C4CA"), FontSize = size,
        TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };

    private DockPanel IconText(string symbol, string value, string? color = null)
    {
        var row = new DockPanel();
        TextBlock icon = Icon(symbol, color);
        icon.Margin = new Thickness(0, 0, 7, 0);
        icon.VerticalAlignment = VerticalAlignment.Top;
        row.Children.Add(icon);
        row.Children.Add(Label(value, color, size: 12));
        return row;
    }

    private StackPanel CoinRow(Coins coins, bool includeZero = false, bool highContrast = false)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        AddCoin(coins.Copper, "C", "Copper", "#E3A67E");
        AddCoin(coins.Silver, "S", "Silver", "#B8D5E4");
        AddCoin(coins.Gold, "G", "Gold", SelectedInk);
        if (row.Children.Count == 0)
            row.Children.Add(Label("Free", highContrast ? "#27231E" : null));
        return row;

        void AddCoin(long amount, string letter, string name, string color)
        {
            if (amount == 0 && !includeZero)
                return;
            var coin = new Border
            {
                Width = 15, Height = 15, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 4, 0),
                Background = Brush(highContrast ? "#463827" : color),
                Child = new TextBlock
                {
                    Text = letter, FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Brush(highContrast ? "#FFF0D7" : "#27231E"),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                }
            };
            var pair = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(row.Children.Count == 0 ? 0 : 8, 0, 0, 0) };
            pair.Children.Add(coin);
            pair.Children.Add(Label(amount.ToString("N0"), highContrast ? "#27231E" : "#ECF0E8"));
            pair.ToolTip = $"{amount:N0} {name.ToLowerInvariant()}";
            AutomationProperties.SetName(pair, $"{amount:N0} {name.ToLowerInvariant()}");
            row.Children.Add(pair);
        }
    }

    private void ShowManagement(string title)
    {
        Management.Visibility = Visibility.Visible;
        ManagementTitle.Text = title;
    }

    private Border MetricChip(string symbol, string value, string? color = null) => new()
    {
        Background = Brush("#253B43"), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 5, 7, 5),
        Margin = new Thickness(0, 4, 6, 4), Child = IconText(symbol, value, color)
    };

    private void SetMeter(ProgressBar meter, double value, double limit, bool lowOrOver = false)
    {
        meter.Maximum = Math.Max(1, limit);
        meter.Value = Math.Clamp(value, 0, meter.Maximum);
        meter.Foreground = Brush(lowOrOver ? InvalidInk : ValidInk);
    }

    private DockPanel ManagementTile(string title, string description, string symbol, Coins? price = null, string? accent = null)
    {
        var tile = new DockPanel { VerticalAlignment = VerticalAlignment.Center };
        var badge = new Border
        {
            Width = 36, Height = 36, CornerRadius = new CornerRadius(6), Background = Brush("#14242D"),
            Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Top, Child = Icon(symbol, accent ?? SelectedInk, 17)
        };
        DockPanel.SetDock(badge, Dock.Left);
        tile.Children.Add(badge);
        var details = new StackPanel();
        TextBlock name = Label(title, "#ECF0E8", size: 13);
        name.FontWeight = FontWeights.SemiBold;
        details.Children.Add(name);
        details.Children.Add(Label(description));
        if (price is { } cost)
        {
            StackPanel costRow = CoinRow(cost);
            costRow.Margin = new Thickness(0, 6, 0, 0);
            details.Children.Add(costRow);
        }
        tile.Children.Add(details);
        return tile;
    }

    private void AddManagementCard(string title, string description, string symbol, Func<Task> action,
        Coins? price = null, bool enabled = true, string? accent = null)
    {
        var button = new Button
        {
            Style = (Style)FindResource("BuildCard"), MinHeight = 68, IsEnabled = enabled,
            Content = ManagementTile(title, description, symbol, price, accent)
        };
        AutomationProperties.SetName(button, price is { } cost ? $"{title} · {Text.Price(cost)}" : title);
        AutomationProperties.SetHelpText(button, description);
        button.Click += async (_, _) => await action();
        ManagementCards.Children.Add(button);
    }

    private static (string Name, string Symbol, string Ink) Category(CatalogItem item) => item.Kind switch
    {
        BuildingKind.Farm => ("Food", "\uE719", "#9BDDA9"),
        BuildingKind.Pantry => ("Storage", "\uE7B8", "#EEBD7F"),
        BuildingKind.Housing => ("Housing", "\uE80F", "#98D4B7"),
        BuildingKind.Power or BuildingKind.Capacity or BuildingKind.Water => ("Utilities", "\uE7E8", "#FFD48F"),
        BuildingKind.Police or BuildingKind.Army => ("Defense", "\uEA18", "#E9A29B"),
        BuildingKind.Civic => ("Civic", "\uE716", "#ADCDDF"),
        _ => ("Decoration", "\uE734", "#ADCDDF")
    };
}

internal sealed class CityGlyph : TextBlock
{
    protected override AutomationPeer? OnCreateAutomationPeer() => null;
}
