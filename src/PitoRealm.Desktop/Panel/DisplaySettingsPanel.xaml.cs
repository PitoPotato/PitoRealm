using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using PitoRealm.Desktop.Wallpaper;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class DisplaySettingsPanel : UserControl
{
    private readonly Action<StripPlacement> apply;
    private readonly Action back;
    private readonly Action close;
    private StripPlacement placement = new();

    public DisplaySettingsPanel(Action<StripPlacement> apply, Action back, Action close)
    {
        this.apply = apply;
        this.back = back;
        this.close = close;
        InitializeComponent();
    }

    public void Refresh(StripPlacement value)
    {
        placement = value;
        ShowStrip.IsChecked = !value.Hidden;
        Display[] displays = Display.List().ToArray();
        Display? current = Display.Find(value.Monitor, displays);
        DisplayStatus.Text = current is null ? "No displays detected."
            : value.Monitor is not null && current.Device != value.Monitor ? "Saved display disconnected. Using the primary display."
            : $"City strip: Display {current.Number}";
        MonitorChoices.Children.Clear();
        MonitorMap.Children.Clear();
        if (current is null)
            return;

        int left = displays.Min(display => display.Bounds.Left);
        int top = displays.Min(display => display.Bounds.Top);
        int width = displays.Max(display => display.Bounds.Right) - left;
        int height = displays.Max(display => display.Bounds.Bottom) - top;
        double scale = Math.Min((MonitorMap.Width - 4) / width, (MonitorMap.Height - 4) / height);
        double offsetX = (MonitorMap.Width - width * scale) / 2;
        double offsetY = (MonitorMap.Height - height * scale) / 2;
        foreach (Display display in displays)
        {
            bool selected = display.Device == current.Device;
            string title = $"Display {display.Number}" + (display.Primary ? " · Primary" : "");
            var label = new StackPanel();
            label.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold });
            label.Children.Add(new TextBlock { Text = $"{display.Width} × {display.Height}", FontSize = 11, Opacity = 0.87 });
            var button = new Button { Content = label, MinHeight = 48, MinWidth = 145, HorizontalContentAlignment = HorizontalAlignment.Left };
            if (selected)
                button.Style = (Style)FindResource("PrimaryButton");
            AutomationProperties.SetName(button, title + (selected ? ", selected" : ""));
            button.Click += (_, _) => Select(display);
            MonitorChoices.Children.Add(button);

            var screen = new Border
            {
                Background = (Brush)FindResource(selected ? "PanelHover" : "PanelSurface"),
                BorderBrush = (Brush)FindResource(selected ? "PanelAccent" : "PanelBorder"),
                BorderThickness = new Thickness(1),
                Width = Math.Max(3, display.Width * scale - 2),
                Height = Math.Max(3, display.Height * scale - 2),
                Child = new TextBlock
                {
                    Text = display.Number.ToString(CultureInfo.InvariantCulture),
                    Foreground = (Brush)FindResource(selected ? "PanelAccent" : "PanelText"),
                    FontSize = 19, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center
                },
                IsHitTestVisible = false
            };
            Canvas.SetLeft(screen, offsetX + (display.Bounds.Left - left) * scale + 1);
            Canvas.SetTop(screen, offsetY + (display.Bounds.Top - top) * scale + 1);
            MonitorMap.Children.Add(screen);
        }
    }

    private void Select(Display display) => apply(placement with { Monitor = display.Device });
    private void OnShowStrip(object sender, RoutedEventArgs e) => apply(placement with { Hidden = ShowStrip.IsChecked != true });
    private void OnBack(object sender, RoutedEventArgs e) => back();
    private void OnClose(object sender, RoutedEventArgs e) => close();
}
