using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using PitoRealm.Core;
using PitoRealm.Desktop.Wallpaper;

namespace PitoRealm.Desktop.Panel;

internal sealed class StudyEditor : Window
{
    private readonly StackPanel fields = new();
    private readonly TextBlock error = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 8) };
    private readonly Button save;
    private readonly Button cancel;
    private Control? firstField;
    private bool saving;

    public StudyEditor(Window owner, string title)
    {
        Owner = owner;
        Title = title;
        Width = 456;
        MaxHeight = Math.Max(320, owner.ActualHeight);
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        SourceInitialized += (_, _) => Native.PreferSquareCorners(new WindowInteropHelper(this).Handle);
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/PitoRealm.Desktop;component/Panel/StreetTheme.xaml")
        });
        Background = (Brush)FindResource("PanelBackground");
        Foreground = (Brush)FindResource("PanelText");
        FontFamily = (FontFamily)FindResource("PanelFont");
        FontSize = 14;
        var content = new DockPanel { Margin = new Thickness(18, 13, 18, 15) };
        var footer = new StackPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        content.Children.Add(footer);
        AutomationProperties.SetLiveSetting(error, AutomationLiveSetting.Polite);
        error.Foreground = (Brush)FindResource("PanelAccent");
        error.Visibility = Visibility.Collapsed;
        footer.Children.Add(error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        footer.Children.Add(actions);
        cancel = new Button { Content = "Cancel", IsCancel = true, MinHeight = 44 };
        actions.Children.Add(cancel);
        save = new Button { Content = "Save", IsDefault = true, MinHeight = 44, Style = (Style)FindResource("PrimaryButton") };
        actions.Children.Add(save);
        content.Children.Add(new ScrollViewer { Content = fields, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = content;
        Loaded += (_, _) => firstField?.Focus();
        Closing += (_, args) => args.Cancel = saving;
    }

    public TextBox TextField(string label, string value, int limit, bool multiline = false)
    {
        return Field(label, new TextBox
        {
            Text = value, MaxLength = limit, AcceptsReturn = multiline, TextWrapping = TextWrapping.Wrap,
            MinHeight = multiline ? 70 : 36, VerticalContentAlignment = multiline ? VerticalAlignment.Top : VerticalAlignment.Center
        });
    }

    public DatePicker DateField(string label, DateOnly? initial, DateOnly? last = null)
    {
        return Field(label, new DatePicker
        {
            SelectedDate = initial?.ToDateTime(TimeOnly.MinValue),
            DisplayDateEnd = last?.ToDateTime(TimeOnly.MinValue),
            MinHeight = 34
        });
    }

    public ComboBox ChoiceField<T>(string label, IReadOnlyList<T> options, string displayPath, T selected)
    {
        return Field(label, new ComboBox
        {
            ItemsSource = options, DisplayMemberPath = displayPath, SelectedItem = selected, MinHeight = 36
        });
    }

    private T Field<T>(string title, T field) where T : Control
    {
        firstField ??= field;
        var label = new Label { Content = title, Target = field, Foreground = Foreground, Padding = new Thickness(0, 4, 0, 5) };
        AutomationProperties.SetLabeledBy(field, label);
        fields.Children.Add(label);
        field.Margin = new Thickness(0, 0, 0, 8);
        fields.Children.Add(field);
        return field;
    }

    public bool Edit(GameService game, Func<StudyCommand?> command)
    {
        save.Click += async (_, _) =>
        {
            if (command() is not { } request)
            {
                ShowError("Check the values in the form.");
                return;
            }
            saving = true;
            save.IsEnabled = cancel.IsEnabled = false;
            try
            {
                CommandResult result = await game.ExecuteAsync(request);
                saving = false;
                if (IsVisible && result.Success)
                    DialogResult = true;
                else
                    ShowError(Text.Error(result.Code));
            }
            catch (ObjectDisposedException) when (!IsVisible)
            {
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                saving = false;
                save.IsEnabled = cancel.IsEnabled = true;
            }
        };
        return ShowDialog() == true;
    }

    private void ShowError(string message)
    {
        error.Text = message;
        error.Visibility = Visibility.Visible;
    }
}
