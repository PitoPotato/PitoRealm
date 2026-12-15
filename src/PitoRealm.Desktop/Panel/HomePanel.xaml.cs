using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using PitoRealm.Core;
using PitoRealm.Desktop.Scene;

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
    private StudyDashboard? dashboard;
    private long dashboardRevision = -1;
    private bool loadingDashboard;
    private readonly DispatcherTimer frames = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private CityPainter? painter;
    private WriteableBitmap? street;
    private int flameStage = -1;
    private int flameFrame;
    private (int, int)? medal;

    // Subject colours for the chart, in the order subjects were made; "No subject" is grey.
    private static readonly Color[] SubjectColors =
    [
        Color.FromRgb(0xFF, 0xC8, 0x6A), Color.FromRgb(0x7F, 0xC8, 0xF0), Color.FromRgb(0x9B, 0xD8, 0x8A),
        Color.FromRgb(0xF0, 0x8A, 0x9A), Color.FromRgb(0xC2, 0xA8, 0xFF), Color.FromRgb(0xF0, 0xA0, 0x60),
        Color.FromRgb(0x73, 0xDA, 0xD1), Color.FromRgb(0xE8, 0xD8, 0x9A)
    ];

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
        frames.Tick += (_, _) => Animate();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                categories = null;
                dashboardRevision = -1;
                game.Updated += OnUpdate;
                Render(game.Latest);
                frames.Start();
            }
            else
            {
                game.Updated -= OnUpdate;
                frames.Stop();
            }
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
        RenderFlame(today);
        RenderMedal(study);
        if (city.StudyRevision != dashboardRevision)
            LoadDashboard(city.StudyRevision);
        PaintStreet(city);

        RenderAlerts(city, today, target, streak);
        RenderGoal(city.World);
    }

    private void RenderFlame(long today)
    {
        int stage = StudyFlame.StageFor(today);
        if (stage != flameStage)
        {
            flameStage = stage;
            Flame.Source = StudyFlame.Image(stage, flameFrame, false);
            AutomationProperties.SetName(Flame, StudyFlame.MascotName(stage, false));
        }
        long[] steps = [30 * 60_000L, 60 * 60_000L, 180 * 60_000L, 270 * 60_000L, 360 * 60_000L];
        long next = steps.FirstOrDefault(step => step > today);
        long previous = steps.LastOrDefault(step => step <= today);
        TodayLine.Text = $"{Short(today)} today";
        TodayProgress.Value = next > 0 ? (today - previous) / (double)(next - previous) : 1;
        FlameNote.Text = next > 0 ? $"The flame grows at {Short(next)} · {Minutes(next - today)} to go" : "Brightest flame of the day";
    }

    private void RenderMedal(StudyTimerProgress? study)
    {
        int count = study?.CurrentStreak ?? 0;
        int milestone = study?.HighestMilestone ?? 0;
        StreakLine.Text = count == 0 ? "No streak yet" : count == 1 ? "1-day streak" : $"{count}-day streak";
        StudyMilestone? next = StudyRules.Milestones.FirstOrDefault(item => item.Days > count);
        StreakNote.Text = next is null ? "Every milestone reached" : $"Next medal at {Text.Quantity(next.Days, "day")} · {Text.Price(next.Reward)}";
        if (medal == (count, milestone))
            return;
        medal = (count, milestone);
        Medal.Source = StudyStreakMedal.Draw(count, milestone);
        AutomationProperties.SetName(Medal, $"Streak medal, {count} days");
    }

    private async void LoadDashboard(long revision)
    {
        if (loadingDashboard)
            return;
        loadingDashboard = true;
        StudyDashboard? loaded;
        try
        {
            loaded = await game.StudyDashboardAsync(1, null).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Study tracking is off for this save: the chart stays empty.
            loaded = null;
        }
        _ = Dispatcher.BeginInvoke(() =>
        {
            loadingDashboard = false;
            dashboardRevision = revision;
            dashboard = loaded;
            RenderPeriod();
        });
    }

    private void OnRangeChanged(object sender, RoutedEventArgs args) => RenderPeriod();

    private void RenderPeriod()
    {
        if (Pie is null || Legend is null)
            return;
        bool month = MonthRange.IsChecked == true;
        StudyPeriod? period = month ? dashboard?.LastThirtyDays : dashboard?.LastSevenDays;
        Pie.Children.Clear();
        Legend.Children.Clear();
        long total = period?.ElapsedMilliseconds ?? 0;
        PieTotal.Text = total >= 10 * 3_600_000L ? $"{total / 3_600_000} h" : Short(total);
        int days = period?.Days.Count ?? (month ? 30 : 7);
        SessionsValue.Text = (period?.SessionCount ?? 0).ToString(CultureInfo.CurrentCulture);
        AverageValue.Text = Short(total / Math.Max(1, days));
        AverageValue.ToolTip = $"Average over {days} days";
        StudyDayTotal? best = period?.Days.MaxBy(day => day.ElapsedMilliseconds);
        BestValue.Text = Short(best?.ElapsedMilliseconds ?? 0);
        BestLabel.Text = best is { ElapsedMilliseconds: > 0 } top ? $"best · {top.Day.ToString("ddd d", CultureInfo.CurrentCulture)}" : "best day";
        if (period is null || total <= 0)
        {
            Pie.Children.Add(Ring(0, 1, Color.FromRgb(0x25, 0x3B, 0x43)));
            Legend.Children.Add(new TextBlock { Text = "No study saved in this range yet.", Style = (Style)FindResource("Muted") });
            return;
        }
        // Up to five subjects by time, then the rest together, so the ring stays readable.
        var slices = period.Subjects.Take(5).Select(subject => (Name: SubjectName(subject.SubjectId), subject.ElapsedMilliseconds,
            Color: SubjectColor(subject.SubjectId))).ToList();
        long rest = total - slices.Sum(slice => slice.ElapsedMilliseconds);
        if (rest > 0)
            slices.Add(("Other", rest, Color.FromRgb(0x8B, 0xA8, 0xAF)));
        double start = 0;
        foreach (var slice in slices)
        {
            double share = slice.ElapsedMilliseconds / (double)total;
            Pie.Children.Add(Ring(start, share, slice.Color));
            start += share;
            var row = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
            var swatch = new Border { Width = 10, Height = 10, Background = new SolidColorBrush(slice.Color), Margin = new Thickness(0, 0, 8, 0) };
            var amount = new TextBlock
            {
                Text = $"{Short(slice.ElapsedMilliseconds)} · {share:P0}", Foreground = (Brush)FindResource("PanelMuted"),
                FontSize = 12, Margin = new Thickness(8, 0, 0, 0)
            };
            DockPanel.SetDock(swatch, Dock.Left);
            DockPanel.SetDock(amount, Dock.Right);
            row.Children.Add(swatch);
            row.Children.Add(amount);
            row.Children.Add(new TextBlock { Text = slice.Name, Foreground = (Brush)FindResource("PanelText"), TextTrimming = TextTrimming.CharacterEllipsis });
            Legend.Children.Add(row);
        }
        AutomationProperties.SetName(Pie, "Study time by subject: " +
            string.Join(", ", slices.Select(slice => $"{slice.Name} {slice.ElapsedMilliseconds / (double)total:P0}")));
    }

    private string SubjectName(string? id) =>
        id is null ? "No subject" : dashboard?.Subjects.FirstOrDefault(subject => subject.Id == id)?.Name ?? "Removed subject";

    private Color SubjectColor(string? id)
    {
        int index = id is null || dashboard is null ? -1 : dashboard.Subjects.ToList().FindIndex(subject => subject.Id == id);
        return index < 0 ? Color.FromRgb(0x6E, 0x80, 0x86) : SubjectColors[index % SubjectColors.Length];
    }

    /// <summary>One slice of a 120-pixel ring, from <paramref name="start"/> for <paramref name="share"/> of the turn.</summary>
    internal static Shape Ring(double start, double share, Color color)
    {
        const double size = 120, thickness = 18, radius = (size - thickness) / 2, center = size / 2;
        var brush = new SolidColorBrush(color);
        if (share >= 0.999)
            return new Ellipse
            {
                Width = size - thickness, Height = size - thickness, Stroke = brush, StrokeThickness = thickness,
                Margin = new Thickness(thickness / 2)
            };
        Point At(double turn) => new(center + radius * Math.Sin(turn * 2 * Math.PI), center - radius * Math.Cos(turn * 2 * Math.PI));
        var figure = new PathFigure { StartPoint = At(start), IsClosed = false };
        figure.Segments.Add(new ArcSegment(At(start + share), new Size(radius, radius), 0, share > 0.5, SweepDirection.Clockwise, true));
        return new System.Windows.Shapes.Path { Data = new PathGeometry([figure]), Stroke = brush, StrokeThickness = thickness };
    }

    private void OnHeroSized(object sender, SizeChangedEventArgs args)
    {
        street = null;
        PaintStreet(game.Latest);
    }

    /// <summary>Paints the real street at half the hero's width, shown at double size so pixels stay square.</summary>
    private void PaintStreet(CitySnapshot? city)
    {
        if (city is null || Hero.ActualWidth < 40)
            return;
        int width = Math.Clamp((int)((Hero.ActualWidth - 4) / 2), 120, 1200);
        if (street is null || street.PixelWidth != width)
        {
            // 48 DPI makes each bitmap pixel two device-independent pixels.
            street = new WriteableBitmap(width, CityPainter.Height, 48, 48, PixelFormats.Bgra32, null);
            Street.Source = street;
        }
        painter ??= new CityPainter();
        uint[] pixels = painter.Paint(city, width, clock.Elapsed);
        street.WritePixels(new Int32Rect(0, 0, width, CityPainter.Height), pixels, width * 4, 0);
    }

    private void Animate()
    {
        if (!IsVisible || !Motion.Enabled || Window.GetWindow(this) is { WindowState: WindowState.Minimized })
            return;
        flameFrame = StudyFlame.NextFrame(flameFrame, false);
        if (flameStage >= 0)
            Flame.Source = StudyFlame.Image(flameStage, flameFrame, false);
        PaintStreet(game.Latest);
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
