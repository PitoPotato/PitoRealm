using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class StudyBoardWindow : Window
{
    private readonly GameService game;
    private readonly Action openMini;
    private readonly StudyTimerPanel timer;
    private StudyDashboard? dashboard;
    private bool refreshing;
    private bool refreshAgain;
    private bool changingTask;
    private bool closed;
    private const int HistoryPageSize = 40;
    private readonly ObservableCollection<StudyHistoryRow> historyRows = [];
    private StudyHistoryCursor? historyCursor;
    private bool loadingHistory;

    public StudyBoardWindow(GameService game, Action openMini, Action openSettings)
    {
        this.game = game;
        this.openMini = openMini;
        InitializeComponent();
        SessionHistory.ItemsSource = historyRows;
        timer = new StudyTimerPanel(game, openSettings);
        TimerContent.Content = timer;
        Icon = TrayIcon.WindowIcon();
        StateChanged += (_, _) => timer.SetWindowMinimized(WindowState == WindowState.Minimized);
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
                game.Updated += OnSnapshot;
            else
                game.Updated -= OnSnapshot;
        };
        Closed += (_, _) =>
        {
            closed = true;
            game.Updated -= OnSnapshot;
        };
        Closing += (_, args) =>
        {
            if (!closed && IsVisible)
            {
                args.Cancel = true;
                Hide();
            }
        };
    }

    public void SetPresentationAvailable(bool available) => timer.SetPresentationAvailable(available);

    public void ShowBoard(bool openTimer = false)
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        if (!IsVisible)
        {
            Pages.SelectedItem = TodayTab;
            Show();
        }
        if (openTimer)
            OpenStudyTimer(null);
        Activate();
        _ = Refresh();
    }

    public void CloseBoard()
    {
        closed = true;
        Close();
    }

    private void OnSnapshot(CitySnapshot snapshot)
    {
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            if (!IsVisible || closed)
                return;
            CitySnapshot latest = game.Latest ?? snapshot;
            UpdateTimerButton(latest);
            if (dashboard is null || latest.StudyRevision != dashboard.Revision || StudyRules.LocalDay(latest.Now) != dashboard.Today)
                _ = Refresh();
        });
    }

    private async Task Refresh()
    {
        if (closed || !IsVisible)
            return;
        if (refreshing)
        {
            refreshAgain = true;
            return;
        }
        refreshing = true;
        try
        {
            do
            {
                refreshAgain = false;
                StudyDashboard next = await game.StudyDashboardAsync(Math.Max(HistoryPageSize, historyRows.Count));
                if (closed || !IsVisible)
                    return;
                dashboard = next;
                Render(next);
                UpdateTimerButton(game.Latest);
            } while (refreshAgain);
        }
        catch (ObjectDisposedException) when (closed)
        {
        }
        catch (Exception ex)
        {
            SetStatus($"Could not load study data. {ex.Message}");
        }
        finally
        {
            refreshing = false;
        }
    }

    private void UpdateTimerButton(CitySnapshot? snapshot)
    {
        string label = snapshot?.ActiveFocus?.StudyBreak?.PausesStudy == true ? "View break" :
            snapshot?.ActiveFocus is null ? "Start study" : "View running timer";
        if (!Equals(OpenTimer.Content, label))
            OpenTimer.Content = label;
    }

    private void Render(StudyDashboard data)
    {
        StudyDate.Text = DisplayDate(data.Today, "dddd, MMMM d");
        long todayMinutes = data.WeekDays.Single(day => day.Day == data.Today).Minutes;
        int doneToday = data.Tasks.Count(row => row.Task.CompletedOn == data.Today);
        TodayTime.Text = Duration(todayMinutes);
        TodaySessions.Text = $"{doneToday} {Plural(doneToday, "task")} completed";
        TodayWeekTime.Text = $"{data.WeekMinutes:N0} / {data.WeeklyTargetMinutes:N0} min";
        TodayWeekBar.Value = Math.Min(1, (double)data.WeekMinutes / data.WeeklyTargetMinutes);
        TodayStreak.Text = $"{data.Streak.Current} {Plural(data.Streak.Current, "day")}";
        TodayStreakTime.Text = data.Streak.QualifiedToday
            ? "Daily streak reached"
            : $"{data.Streak.TodayMinutes} / {StudyRules.DailyStreakMinutes} min for today";

        RenderPlan(data);
        RenderProgress(data);
        for (int index = 0; index < data.History.Count; index++)
        {
            StudyHistoryRow row = HistoryRow(data, data.History[index]);
            if (index == historyRows.Count)
                historyRows.Add(row);
            else if (historyRows[index] != row)
                historyRows[index] = row;
        }
        while (historyRows.Count > data.History.Count)
            historyRows.RemoveAt(historyRows.Count - 1);
        EmptyHistory.Visibility = historyRows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        SessionHistory.Visibility = historyRows.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        historyCursor = data.HistoryCursor;
        MoreHistory.Visibility = historyCursor is not null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RenderPlan(StudyDashboard data)
    {
        TodayTasks.Children.Clear();
        StudyTaskProgress[] open = data.Tasks.Where(row => row.Task.CompletedOn is null)
            .OrderBy(row => row.Task.DueOn ?? DateOnly.MaxValue).ToArray();
        StudyTaskProgress[] today = open.Where(row => row.Task.DueOn <= data.Today ||
            row.RemainingTodayMinutes > 0 || row.TodayMinutes is null && row.Task.DueOn is null).ToArray();
        if (today.Length == 0)
        {
            var empty = new StackPanel();
            empty.Children.Add(Muted(open.Length > 0 ? "You’re caught up for today. Your upcoming work is in Plan."
                : "Add a subject and a task to plan what to study next."));
            empty.Children.Add(ActionButton("Open plan", () => Pages.SelectedItem = PlanTab));
            TodayTasks.Children.Add(Card(empty));
        }
        foreach (StudyTaskProgress row in today)
            TodayTasks.Children.Add(TaskCard(data, row, showSubject: true));

        RecentSession.Children.Clear();
        if (data.History.FirstOrDefault(entry => entry.Day == data.Today) is { } recent)
        {
            RecentSession.Children.Add(Heading("Last session today"));
            RecentSession.Children.Add(SessionCard(data, recent));
        }

        NewTask.IsEnabled = data.Subjects.Count > 0;
        SubjectPlans.Children.Clear();
        if (data.Subjects.Count == 0)
            SubjectPlans.Children.Add(Muted("Add your first subject to organize tasks and time goals."));
        foreach (StudySubject subject in data.Subjects)
        {
            var group = new StackPanel { Margin = new Thickness(0, 0, 0, 15) };
            group.Children.Add(Row(Heading(subject.Name),
                ActionButton("Rename", () => EditSubject(subject)),
                ActionButton("Add task", () => EditTask(null, subject))));
            StudyTaskProgress[] tasks = open.Where(row => row.Task.SubjectId == subject.Id).ToArray();
            if (tasks.Length == 0)
                group.Children.Add(Muted("No open tasks."));
            foreach (StudyTaskProgress row in tasks)
                group.Children.Add(TaskCard(data, row, showSubject: false));

            StudyTaskProgress[] completed = data.Tasks.Where(row => row.Task.SubjectId == subject.Id && row.Task.CompletedOn is not null)
                .OrderByDescending(row => row.Task.CompletedOn).ToArray();
            if (completed.Length > 0)
            {
                var done = new StackPanel { Margin = new Thickness(0, 5, 0, 0) };
                foreach (StudyTaskProgress row in completed)
                    done.Children.Add(TaskCard(data, row, showSubject: false));
                group.Children.Add(new Expander { Header = $"Completed ({completed.Length})", Content = done, Margin = new Thickness(0, 7, 0, 0) });
            }
            SubjectPlans.Children.Add(group);
        }
    }

    private void RenderProgress(StudyDashboard data)
    {
        WeekSummary.Text = $"{data.WeekMinutes:N0} / {data.WeeklyTargetMinutes:N0} min · " +
            $"{data.TasksCompletedThisWeek} {Plural(data.TasksCompletedThisWeek, "task")} completed";
        WeekChart.Children.Clear();
        double maximum = Math.Max(1, data.WeekDays.Max(day => day.Minutes));
        foreach (StudyDay day in data.WeekDays)
        {
            var bar = new ProgressBar
            {
                Maximum = maximum, Value = day.Minutes, Orientation = Orientation.Vertical, Height = 58, Width = 13,
                Foreground = (Brush)FindResource("PanelAccent"), Background = (Brush)FindResource("PanelSurface"),
                Margin = new Thickness(0, 3, 0, 4)
            };
            AutomationProperties.SetName(bar, $"{DisplayDate(day.Day, "dddd")}, {day.Minutes} minutes");
            var column = new StackPanel();
            TextBlock minutes = Body(day.Minutes.ToString(CultureInfo.CurrentCulture));
            minutes.TextAlignment = TextAlignment.Center;
            minutes.Margin = new Thickness(0);
            column.Children.Add(minutes);
            column.Children.Add(bar);
            var label = Muted(DisplayDate(day.Day, "ddd"));
            label.TextAlignment = TextAlignment.Center;
            column.Children.Add(label);
            WeekChart.Children.Add(column);
        }
        SubjectTime.Children.Clear();
        foreach (StudySubjectTime subject in data.WeekSubjects)
            SubjectTime.Children.Add(Card(Row(Body(SubjectName(data, subject.SubjectId)), Body(Duration(subject.Minutes)))));
        if (data.WeekSubjects.Count == 0)
            SubjectTime.Children.Add(Muted("Your saved sessions will appear here this week."));

        StudyMilestone? next = StudyRules.Milestones.FirstOrDefault(item => !data.Streak.UnlockedDays.Contains(item.Days));
        string nextText = next is null ? "All milestones earned." : $"Next reward at {next.Days} {Plural(next.Days, "day")}.";
        StreakSummary.Text = $"Best streak {data.Streak.Best} {Plural(data.Streak.Best, "day")} · " +
            $"{StudyRules.DailyStreakMinutes} min per day · {nextText}";
        Milestones.Children.Clear();
        foreach (StudyMilestone milestone in StudyRules.Milestones)
        {
            bool earned = data.Streak.UnlockedDays.Contains(milestone.Days);
            var tile = new StackPanel();
            var title = Body($"{milestone.Days} {Plural(milestone.Days, "day")} · {milestone.Name}");
            title.FontWeight = FontWeights.SemiBold;
            if (earned)
                title.Foreground = StudyStreakMedal.FrameBrush(milestone.Days);
            tile.Children.Add(title);
            string extra = milestone.Days == StudyRules.MiniFrameMilestone ? " + thicker MINI frame" : "";
            tile.Children.Add(Muted($"{Text.Price(milestone.Reward)}{extra}"));
            tile.Children.Add(Muted(earned ? "Earned" : milestone == next ? "Next milestone" : "Locked"));
            Border card = Card(tile);
            card.Width = 255;
            card.Margin = new Thickness(0, 0, 8, 8);
            Milestones.Children.Add(card);
        }
    }

    private Border TaskCard(StudyDashboard data, StudyTaskProgress row, bool showSubject)
    {
        StudyTask task = row.Task;
        var details = new StackPanel();
        var title = Body(task.Title);
        title.FontWeight = FontWeights.SemiBold;
        details.Children.Add(title);
        var meta = new List<string>();
        if (showSubject)
            meta.Add(SubjectName(data, task.SubjectId));
        if (task.CompletedOn is { } done)
            meta.Add($"Completed {DisplayDate(done, "MMM d")}");
        else if (task.DueOn is { } due)
            meta.Add(due < data.Today ? $"Overdue since {DisplayDate(due, "MMM d")}" :
                due == data.Today ? "Due today" : $"Due {DisplayDate(due, "MMM d, yyyy")}");
        meta.Add(task.TargetMinutes is { } target ? $"{row.Minutes:N0} / {target:N0} min logged" : $"{Duration(row.Minutes)} logged");
        details.Children.Add(Muted(string.Join(" · ", meta)));

        if (row.TodayMinutes is { } today && row.RemainingTodayMinutes is { } remaining)
        {
            string timing = remaining > 0 ? $"Today {remaining:N0} of {today:N0} min left" :
                row.Minutes >= task.TargetMinutes ? "Time goal reached" : "Today’s planned time reached";
            if (row.TomorrowMinutes is > 0 and { } tomorrow)
                timing += $" · From tomorrow {tomorrow:N0} min/day";
            details.Children.Add(Body(timing));
        }

        var actions = new List<FrameworkElement>();
        if (task.CompletedOn is null)
            actions.Add(ActionButton("Study", () => OpenStudyTimer(task)));
        actions.Add(ActionButton("Edit", () => EditTask(task, null)));
        actions.Add(ActionButton(task.CompletedOn is null ? "Done" : "Reopen", () => _ = ToggleDone(task)));
        return Card(Row(details, actions.ToArray()));
    }

    private sealed record StudyHistoryRow(StudyEntry Entry, string Title, string Detail, string Summary, string Note, StudyTask? Task);

    private static StudyHistoryRow HistoryRow(StudyDashboard data, StudyEntry entry)
    {
        StudyTask? task = data.Tasks.FirstOrDefault(row => row.Task.Id == entry.TaskId)?.Task;
        string source = entry.Source switch { StudySource.Manual => "Manual", StudySource.Imported => "Imported timer", _ => "Timer" };
        string subject = SubjectName(data, entry.SubjectId);
        string duration = entry.TimerSummary is { } timer
            ? StudyTimerDisplay.Progress(entry.ElapsedMilliseconds, timer.TargetMinutes)
            : Duration(entry.ElapsedMilliseconds / 60_000, entry.ElapsedMilliseconds > 0);
        string dateAndSource = $"{DisplayDate(entry.Day, "MMM d, yyyy")} · {source}";
        string summary = entry.TimerSummary is { } details ? StudyTimerDisplay.SummaryDetails(details) : "";
        return new(entry, $"{duration} · {subject}", task is null ? dateAndSource : $"{task.Title} · {dateAndSource}",
            summary, entry.Note, task);
    }

    private Border SessionCard(StudyDashboard data, StudyEntry entry)
    {
        StudyHistoryRow row = HistoryRow(data, entry);
        var details = new StackPanel();
        details.Children.Add(Body(row.Title));
        details.Children.Add(Muted(row.Detail));
        if (row.Summary.Length > 0)
            details.Children.Add(Muted(row.Summary));
        if (entry.Note.Length > 0)
            details.Children.Add(Body(row.Note));
        var actions = new List<FrameworkElement>();
        if (row.Task is { CompletedOn: null } task)
        {
            actions.Add(ActionButton("Continue", () => OpenStudyTimer(task)));
            actions.Add(ActionButton("Mark done", () => _ = ToggleDone(task)));
        }
        actions.Add(ActionButton("Add or edit note", () => EditSession(entry)));
        return Card(Row(details, actions.ToArray()));
    }

    private async Task ToggleDone(StudyTask task)
    {
        if (changingTask)
            return;
        changingTask = true;
        try
        {
            CommandResult result = await game.ExecuteAsync(new SetStudyTaskDone(task.Id, task.CompletedOn is null));
            SetStatus(result.Success ? task.CompletedOn is null ? "Task completed." : "Task reopened." : Text.Error(result.Code));
            if (result.Success)
                await Refresh();
        }
        catch (ObjectDisposedException) when (closed)
        {
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message);
        }
        finally
        {
            changingTask = false;
        }
    }

    private void EditSubject(StudySubject? subject)
    {
        var editor = new StudyEditor(this, subject is null ? "Add subject" : "Rename subject");
        TextBox name = editor.TextField("Subject name", subject?.Name ?? "", 60);
        if (editor.Edit(game, () => new SaveStudySubject(name.Text, subject?.Id)))
            _ = Refresh();
    }

    private void EditTask(StudyTask? task, StudySubject? initialSubject)
    {
        if (dashboard is not { } data || data.Subjects.Count == 0)
            return;
        var editor = new StudyEditor(this, task is null ? "Add task or goal" : "Edit task or goal");
        TextBox title = editor.TextField("Task title", task?.Title ?? "", 120);
        StudySubject selected = data.Subjects.FirstOrDefault(subject => subject.Id == task?.SubjectId)
            ?? initialSubject ?? data.Subjects[0];
        ComboBox subject = editor.ChoiceField("Subject", data.Subjects, nameof(StudySubject.Name), selected);
        DatePicker due = editor.DateField("Due date (optional for untimed tasks)", task?.DueOn);
        TextBox minutes = editor.TextField("Target minutes (optional, requires a due date)", task?.TargetMinutes?.ToString(CultureInfo.CurrentCulture) ?? "", 6);

        if (editor.Edit(game, () =>
        {
            if (subject.SelectedItem is not StudySubject chosen || !TryDate(due, out DateOnly? day) ||
                !TryMinutes(minutes, out int? target))
                return null;
            return new SaveStudyTask(title.Text, chosen.Id, day, target, task?.Id);
        }))
            _ = Refresh();
    }

    private void EditSession(StudyEntry? entry)
    {
        if (dashboard is not { } data)
            return;
        var editor = new StudyEditor(this, entry is null ? "Log study time" : "Edit study session");
        DatePicker? date = entry is null ? editor.DateField("Study date", data.Today, data.Today) : null;
        TextBox? minutes = entry is null ? editor.TextField("Minutes studied", "", 4) : null;
        var categories = new List<Category> { new("Uncategorized", null, null) };
        foreach (StudySubject subject in data.Subjects)
        {
            categories.Add(new(subject.Name, subject.Id, null));
            categories.AddRange(data.Tasks.Where(row => row.Task.SubjectId == subject.Id)
                .Select(row => new Category($"{subject.Name}  ›  {row.Task.Title}", subject.Id, row.Task.Id)));
        }
        Category selected = categories.FirstOrDefault(item => item.TaskId is not null && item.TaskId == entry?.TaskId)
            ?? categories.First(item => item.TaskId is null && item.SubjectId == entry?.SubjectId);
        ComboBox category = editor.ChoiceField("Subject or task", categories, nameof(Category.Label), selected);
        TextBox note = editor.TextField("What did you finish or want to do next? (optional)", entry?.Note ?? "", 500, multiline: true);
        if (editor.Edit(game, () =>
        {
            if (category.SelectedItem is not Category chosen)
                return null;
            if (entry is not null)
                return new UpdateStudyEntry(entry.Id, chosen.SubjectId, chosen.TaskId, note.Text);
            if (!TryDate(date!, out DateOnly? day) || day is null || !TryMinutes(minutes!, out int? duration) || duration is null)
                return null;
            return new LogStudy(day.Value, duration.Value, chosen.SubjectId, chosen.TaskId, note.Text);
        }))
        {
            SetStatus(entry is null ? "Study time saved." : "Session updated.");
            _ = Refresh();
        }
    }

    private void OnWeeklyGoal(object sender, RoutedEventArgs args)
    {
        if (dashboard is not { } data)
            return;
        var editor = new StudyEditor(this, "Edit weekly goal");
        TextBox target = editor.TextField("Minutes per week (Monday through Sunday)",
            data.WeeklyTargetMinutes.ToString(CultureInfo.CurrentCulture), 5);
        if (editor.Edit(game, () => TryMinutes(target, out int? minutes) && minutes is { } value ?
            new SetWeeklyStudyTarget(value) : null))
            _ = Refresh();
    }

    private void OpenStudyTimer(StudyTask? task)
    {
        Pages.SelectedItem = TimerTab;
        timer.Open(task);
    }

    private void OnOpenTimer(object sender, RoutedEventArgs args) => OpenStudyTimer(null);
    private void OnOpenMini(object sender, RoutedEventArgs args) => openMini();
    private void OnLogStudy(object sender, RoutedEventArgs args) => EditSession(null);
    private void OnNewSubject(object sender, RoutedEventArgs args) => EditSubject(null);
    private void OnNewTask(object sender, RoutedEventArgs args) => EditTask(null, null);

    private void OnEditHistory(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: StudyHistoryRow row })
            EditSession(row.Entry);
    }

    private async void OnMoreHistory(object sender, RoutedEventArgs args)
    {
        if (loadingHistory || refreshing || dashboard is not { } data || historyCursor is not { } cursor)
            return;
        loadingHistory = true;
        MoreHistory.IsEnabled = false;
        try
        {
            StudyHistoryPage page = await game.StudyHistoryAsync(cursor, HistoryPageSize);
            if (closed || !IsVisible || !ReferenceEquals(dashboard, data))
                return;
            if (page.Revision != data.Revision)
            {
                await Refresh();
                return;
            }
            foreach (StudyEntry entry in page.Entries)
                historyRows.Add(HistoryRow(data, entry));
            historyCursor = page.Next;
            MoreHistory.Visibility = historyCursor is not null ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (ObjectDisposedException) when (closed)
        {
        }
        catch (Exception ex)
        {
            SetStatus($"Could not load older sessions. {ex.Message}");
        }
        finally
        {
            loadingHistory = false;
            MoreHistory.IsEnabled = true;
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs args)
    {
        if (args.Key == Key.M && Keyboard.Modifiers == ModifierKeys.Control)
        {
            args.Handled = true;
            openMini();
        }
        else if (args.Key == Key.Escape)
        {
            args.Handled = true;
            Hide();
        }
    }

    private void SetStatus(string text)
    {
        StatusText.Text = text;
        StatusBanner.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private Border Card(UIElement child) => new()
    {
        Child = child, Background = (Brush)FindResource("StreetNav"), Margin = new Thickness(0, 0, 0, 6),
        Padding = new Thickness(12, 8, 12, 8)
    };

    private static DockPanel Row(UIElement body, params FrameworkElement[] actions)
    {
        var row = new DockPanel { LastChildFill = true };
        var side = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (FrameworkElement action in actions)
            side.Children.Add(action);
        DockPanel.SetDock(side, Dock.Right);
        row.Children.Add(side);
        row.Children.Add(body);
        return row;
    }

    private static Button ActionButton(string label, Action action)
    {
        var button = new Button
        {
            Content = label, MinHeight = 44, Margin = new Thickness(6, 0, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        button.Click += (_, _) => action();
        return button;
    }

    private TextBlock Body(string text) => new()
    {
        Text = text, Foreground = (Brush)FindResource("PanelText"),
        TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 8, 2)
    };
    private TextBlock Muted(string text) => new() { Text = text, Style = (Style)FindResource("Muted"), Margin = new Thickness(0, 2, 8, 2) };
    private TextBlock Heading(string text) => new() { Text = text, Style = (Style)FindResource("StudySection"), TextWrapping = TextWrapping.Wrap };

    private static string SubjectName(StudyDashboard data, string? id) =>
        data.Subjects.FirstOrDefault(subject => subject.Id == id)?.Name ?? "Uncategorized";

    private static string DisplayDate(DateOnly day, string format) => day.ToString(format, CultureInfo.CurrentUICulture);
    private static string Plural(int count, string word) => count == 1 ? word : word + "s";

    private static string Duration(long minutes, bool underMinute = false)
    {
        if (minutes == 0 && underMinute)
            return "<1 min";
        if (minutes < 60)
            return $"{minutes:N0} min";
        return minutes % 60 == 0 ? $"{minutes / 60:N0} hr" : $"{minutes / 60:N0} hr {minutes % 60} min";
    }

    private static bool TryMinutes(TextBox field, out int? minutes)
    {
        string text = field.Text.Trim();
        bool parsed = int.TryParse(text, out int value);
        minutes = parsed ? value : null;
        return parsed || text.Length == 0;
    }

    private static bool TryDate(DatePicker field, out DateOnly? date)
    {
        string text = field.Text.Trim();
        bool parsed = DateOnly.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out DateOnly value);
        date = parsed ? value : null;
        return parsed || text.Length == 0;
    }

    private sealed record Category(string Label, string? SubjectId, string? TaskId);
}
