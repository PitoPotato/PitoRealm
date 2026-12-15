using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

/// <summary>
/// The first page of the workspace: start studying in one press, see the streak, and act on what needs attention
/// in the city without searching the tabs for it.
/// </summary>
internal sealed partial class HomePanel : UserControl
{
    internal enum CityPage { Street, Services, Incidents, Eras }

    private static readonly int[] Presets = [30, 60, 180];
    private readonly GameService game;
    private readonly Action<CityPage> openCity;
    private readonly Action openTimer;
    private int minutes = 30;
    private bool busy;
    private bool loadingCategories;
    private StudyCategories? categories;

    public HomePanel(GameService game, Action<CityPage> openCity, Action openTimer)
    {
        this.game = game;
        this.openCity = openCity;
        this.openTimer = openTimer;
        InitializeComponent();
        foreach (int preset in Presets)
        {
            var button = new RadioButton
            {
                GroupName = "HomeDuration", Tag = preset, Margin = new Thickness(0, 0, preset == Presets[^1] ? 0 : 6, 0),
                Style = (Style)FindResource("TimerChoice"), IsChecked = preset == minutes,
                Content = new StackPanel
                {
                    Children =
                    {
                        new TextBlock { Text = Length(preset), TextAlignment = TextAlignment.Center },
                        new TextBlock
                        {
                            Text = Text.Price(Rules.FocusEarnings(preset)), FontSize = 11, TextAlignment = TextAlignment.Center,
                            Foreground = (Brush)FindResource("PanelMuted")
                        }
                    }
                }
            };
            AutomationProperties.SetName(button, $"{Length(preset)}, {Text.Price(Rules.FocusEarnings(preset))}");
            button.Checked += (_, _) =>
            {
                minutes = preset;
                Render(game.Latest);
            };
            Durations.Children.Add(button);
        }
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                categories = null;
                game.Updated += OnUpdate;
                Render(game.Latest);
            }
            else
                game.Updated -= OnUpdate;
        };
    }

    private void OnUpdate(CitySnapshot snapshot) => _ = Dispatcher.BeginInvoke(() =>
    {
        if (IsVisible)
            Render(game.Latest ?? snapshot);
    });

    public void Render(CitySnapshot? city)
    {
        DateTime now = DateTime.Now;
        Greeting.Text = now.Hour < 12 ? "Good morning" : now.Hour < 18 ? "Good afternoon" : "Good evening";
        DateLine.Text = now.ToString("dddd, MMMM d", CultureInfo.CurrentCulture);
        if (city is null)
            return;

        bool running = city.ActiveFocus is not null;
        Durations.IsEnabled = !running && !busy;
        StartButton.IsEnabled = !busy;
        StartButton.Content = running ? "Open the running session" : $"Start {Length(minutes)}";
        ChangeSubject.Content = SubjectLabel(city);
        if (!busy && StartNote.Text.Length == 0)
            StartNote.Text = running ? "" : "Uses your last subject and Timer options.";

        StudyTimerProgress? study = city.StudyTimer;
        long today = study?.TodayMilliseconds ?? 0;
        long target = StudyRules.DailyStreakMinutes * 60_000L;
        int streak = study?.CurrentStreak ?? 0;
        StreakLine.Text = streak == 0 ? "No streak yet" : streak == 1 ? "1-day streak" : $"{streak}-day streak";
        StreakNote.Text = today >= target ? "Today counts. Well done." :
            streak > 0 ? $"{Minutes(target - today)} more today keeps it going." : $"Study {Minutes(target)} today to start one.";
        TodayProgress.Value = Math.Min(1, today / (double)target);
        TodayLine.Text = $"{Short(today)} of {Short(target)} today";

        RenderAlerts(city, today, target, streak);
        RenderGoal(city.World);
    }

    private static string Minutes(long milliseconds) => Short((milliseconds + 59_999) / 60_000 * 60_000);

    private static string Length(int minutes) => minutes % 60 == 0 && minutes > 60 ? $"{minutes / 60} hr" : $"{minutes} min";

    private static string Short(long milliseconds)
    {
        long total = milliseconds / 60_000;
        return total < 60 ? $"{total} min" : total % 60 == 0 ? $"{total / 60} h" : $"{total / 60} h {total % 60} min";
    }

    private string SubjectLabel(CitySnapshot city)
    {
        if (categories is null)
            LoadCategories();
        FocusView? focus = city.ActiveFocus ?? city.LastFocus;
        StudySubject? subject = categories?.Subjects.FirstOrDefault(item => item.Id == focus?.StudySubjectId);
        StudyTask? task = categories?.Tasks.FirstOrDefault(item => item.Id == focus?.StudyTaskId && item.CompletedOn is null);
        string text = subject is null ? "No subject" : task is null ? subject.Name : $"{subject.Name} · {task.Title}";
        AutomationProperties.SetName(ChangeSubject, $"Studying {text}. Change on the Timer tab");
        return $"{text} ▾";
    }

    private async void LoadCategories()
    {
        if (loadingCategories)
            return;
        loadingCategories = true;
        StudyCategories loaded;
        try
        {
            loaded = await game.StudyCategoriesAsync().ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Study tracking is off for this save: Home still starts sessions without a subject.
            loaded = new StudyCategories(0, [], []);
        }
        _ = Dispatcher.BeginInvoke(() =>
        {
            categories = loaded;
            loadingCategories = false;
            Render(game.Latest);
        });
    }

    private void RenderAlerts(CitySnapshot city, long today, long target, int streak)
    {
        Alerts.Children.Clear();
        WorldView? w = city.World;
        if (w?.Event is { Drill: false } incident)
            AddAlert("#F2C14E", incident.Stage == WorldEventStage.Warning ? $"{incident.Name} is coming" : $"{incident.Name} under way",
                "Check defense and supplies before it reaches the city.", "Open incidents", () => openCity(CityPage.Incidents));
        if (w?.Food.HoursLeft is { } hours && hours <= 24 && w.Population > 0)
            AddAlert("#E07A5F", $"Food runs out in {Text.Duration((long)(hours * 3_600_000m))}",
                $"Production {w.Food.Production:N0}/h, demand {w.Food.Demand:N0}/h.", "Open food", () => openCity(CityPage.Services));
        if (w?.PowerGrid is { DrawPerHour: > 0 } grid && grid.StoredUnits / grid.DrawPerHour < 24)
            AddAlert("#E07A5F", $"Power reserve runs out in {Text.Duration((long)(grid.StoredUnits / grid.DrawPerHour * 3_600_000m))}",
                $"Demand {grid.DemandPerHour:N0} EU/h, local supply {grid.LocalSupplyPerHour:N0} EU/h.", "Open services",
                () => openCity(CityPage.Services));
        if (city.ActiveFocus is null && today < target && streak > 0)
            AddAlert("#8FD1A8", $"Your {streak}-day streak needs {Minutes(target - today)} today",
                "Study before midnight to keep it, or a freeze will be used if you have one.", "Start now", () => _ = Start());
        if (w?.Advancement is { Ready: true } && w.Era < Era.Future)
            AddAlert("#FFD48F", $"Ready to advance to {WorldRules.For(w.Era + 1).Name}",
                "Every requirement is met. Advancing costs coins.", "Open eras", () => openCity(CityPage.Eras));
        if (Alerts.Children.Count == 0)
            Alerts.Children.Add(new Border
            {
                Background = (Brush)FindResource("CityInset"), BorderBrush = (Brush)FindResource("CityEdge"),
                BorderThickness = new Thickness(1), Padding = new Thickness(14, 12, 14, 12),
                Child = new TextBlock
                {
                    Text = w is null ? "Nothing needs you right now." : "All clear. Your city is fed, powered and safe.",
                    Foreground = new SolidColorBrush(Color.FromRgb(0x8F, 0xD1, 0xA8)), FontWeight = FontWeights.SemiBold
                }
            });
    }

    private void AddAlert(string color, string title, string detail, string action, Action act)
    {
        var button = new Button { Content = action, Padding = new Thickness(14, 6, 14, 6), VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(button, $"{action}: {title}");
        button.Click += (_, _) => act();
        DockPanel.SetDock(button, Dock.Right);
        var mark = new Border
        {
            Width = 10, Height = 10, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center,
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color))
        };
        DockPanel.SetDock(mark, Dock.Left);
        var text = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };
        text.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("PanelText") });
        text.Children.Add(new TextBlock { Text = detail, Style = (Style)FindResource("Muted"), TextWrapping = TextWrapping.Wrap });
        var row = new DockPanel { LastChildFill = true };
        row.Children.Add(button);
        row.Children.Add(mark);
        row.Children.Add(text);
        Alerts.Children.Add(new Border
        {
            Background = (Brush)FindResource("CityInset"), BorderBrush = (Brush)FindResource("CityEdge"),
            BorderThickness = new Thickness(1), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, 0, 0, 6), Child = row
        });
    }

    private void RenderGoal(WorldView? w)
    {
        if (w?.Advancement is not { } goal || w.Era >= Era.Future)
        {
            GoalCard.Visibility = Visibility.Collapsed;
            return;
        }
        GoalCard.Visibility = Visibility.Visible;
        EraGoal target = goal.Target;
        var checks = new (bool Met, string Missing)[]
        {
            (goal.StudyMinutes >= target.Hours * 60, $"{Text.Duration((target.Hours * 60 - goal.StudyMinutes) * 60_000)} more focus this era"),
            (goal.Plots >= target.Plots, $"{target.Plots - goal.Plots} more lots"),
            (goal.Population >= target.Population && goal.Population <= goal.Capacity, $"{target.Population} residents with homes"),
            (goal.Shelter >= target.Shelter, $"{target.Shelter - goal.Shelter} more shelter spaces"),
            (goal.Supply * 100 >= goal.Demand * target.LocalPercent, $"{target.LocalPercent}% local power"),
            (goal.Stored >= target.ReserveHours * goal.Draw, $"{target.ReserveHours} h power reserve")
        };
        int met = checks.Count(check => check.Met);
        GoalTitle.Text = $"Next goal · Advance to {WorldRules.For(w.Era + 1).Name} · {met} of {checks.Length}";
        GoalProgress.Value = met / (double)checks.Length;
        GoalNote.Text = met == checks.Length ? "All requirements met." :
            "Missing: " + string.Join(", ", checks.Where(check => !check.Met).Select(check => check.Missing));
    }

    private async void OnStart(object sender, RoutedEventArgs args)
    {
        if (game.Latest?.ActiveFocus is not null)
        {
            openTimer();
            return;
        }
        await Start();
    }

    private async Task Start()
    {
        if (busy)
            return;
        busy = true;
        StartNote.Text = "";
        Render(game.Latest);
        try
        {
            FocusView? last = game.Latest?.LastFocus;
            CommandResult result = await game.StartStudyAsync(minutes, game.FocusSettings,
                last?.StudyTaskId is null ? last?.StudySubjectId : null, last?.StudyTaskId);
            // The last task may be finished or its subject removed since: study without it instead of failing.
            if (!result.Success && result.Code.StartsWith("study_", StringComparison.Ordinal))
                result = await game.StartStudyAsync(minutes, game.FocusSettings, null, null);
            if (result.Success)
                openTimer();
            else
                StartNote.Text = Text.Error(result.Code);
        }
        catch (Exception)
        {
            StartNote.Text = "Could not start the timer. Try again.";
        }
        finally
        {
            busy = false;
            Render(game.Latest);
        }
    }

    private void OnOpenTimer(object sender, RoutedEventArgs args) => openTimer();

    private void OnEras(object sender, RoutedEventArgs args) => openCity(CityPage.Eras);
}
