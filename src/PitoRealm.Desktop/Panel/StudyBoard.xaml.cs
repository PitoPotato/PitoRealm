using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class StudyBoard : UserControl
{
    private readonly GameService game;
    private readonly Window owner;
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
    private StudyHistoryFilter? historyFilter;
    private bool loadingHistory;

    public StudyBoard(GameService game, Window owner, Action openMini, Action openSettings)
    {
        this.game = game;
        this.owner = owner;
        this.openMini = openMini;
        InitializeComponent();
        SessionHistory.ItemsSource = historyRows;
        timer = new StudyTimerPanel(game, openSettings);
        TimerContent.Content = timer;
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible)
            {
                game.Updated += OnSnapshot;
                UpdateTimerButton(game.Latest);
                _ = Refresh();
            }
            else
                game.Updated -= OnSnapshot;
        };
    }

    public void SetPresentationAvailable(bool available) => timer.SetPresentationAvailable(available);

    public void SetWindowMinimized(bool minimized) => timer.SetWindowMinimized(minimized);

    public void CloseBoard()
    {
        closed = true;
        game.Updated -= OnSnapshot;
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
                StudyHistoryFilter? filter = historyFilter;
                StudyDashboard next = await game.StudyDashboardAsync(Math.Max(HistoryPageSize, historyRows.Count), filter);
                if (closed || !IsVisible)
                    return;
                if (filter != historyFilter)
                    continue;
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
        TodayStreakTime.Text = (data.Streak.QualifiedToday
            ? "Daily streak reached"
            : $"{data.Streak.TodayMinutes} / {StudyRules.DailyStreakMinutes} min for today") +
            $" · {data.Streak.FreezeCards}/{StudyRules.MaximumFreezeCards} freezes";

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
        historyCursor = data.HistoryCursor;
        UpdateHistoryPresentation();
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
        if (data.LastSessionToday is { } recent)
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
        RenderPeriod(data);
        RenderStudyCalendar(data.YearDays);

        StudyStreak streak = data.Streak;
        StudyMilestone? next = StudyRules.Milestones.FirstOrDefault(item => !streak.UnlockedDays.Contains(item.Days));
        string nextText = next is null ? "All milestones earned." : $"Next reward at {next.Days} {Plural(next.Days, "day")}.";
        string frozen = streak.FrozenDays > 0
            ? $" {streak.FrozenDays} missed {Plural(streak.FrozenDays, "day")} covered by a freeze." : "";
        string freeze = streak.FreezeEarnedThisWeek
            ? "This week’s freeze is earned."
            : $"{streak.WeekTimerMinutes:N0} / {data.WeeklyTargetMinutes:N0} timer min this week earns a freeze.";
        StreakSummary.Text = $"Best streak {streak.Best} {Plural(streak.Best, "day")} · " +
            $"{StudyRules.DailyStreakMinutes} min per day · {nextText}{frozen}\n" +
            $"Freezes {streak.FreezeCards}/{StudyRules.MaximumFreezeCards}: each covers one missed day after it was earned. {freeze}\n" +
            $"After {StudyRules.LastMilestoneDays} days: 1 silver every {StudyRules.BonusSilverDays} days and 1 gold every " +
            $"{StudyRules.BonusGoldDays} days. A rebuilt streak pays {StudyRules.RebuildPercent}% of a milestone again, " +
            $"once per milestone every {StudyRules.RebuildCooldownDays} days.";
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
            tile.Children.Add(Muted(earned
                ? $"Earned · rebuild pays {Text.Price(StudyRules.RebuildReward(milestone.Reward))}"
                : milestone == next ? "Next milestone" : "Locked"));
            Border card = Card(tile);
            card.Width = 255;
            card.Margin = new Thickness(0, 0, 8, 8);
            Milestones.Children.Add(card);
        }
    }

    private void OnStudyRangeChanged(object sender, RoutedEventArgs args)
    {
        if (dashboard is { } data)
            RenderPeriod(data);
    }

    private void RenderPeriod(StudyDashboard data)
    {
        bool showDays = TodayRange.IsChecked != true;
        StudyPeriod? period = !showDays ? data.TodayPeriod :
            CalendarRange.IsChecked == true ? data.CalendarWeek : data.LastSevenDays;
        if (period is null)
            return;

        PeriodDates.Text = DateRange(period.Start, period.End);
        PeriodDuration.Text = StudyDuration(period.ElapsedMilliseconds);
        PeriodSessions.Text = $"{period.SessionCount:N0} saved {(period.SessionCount == 1 ? "session" : "sessions")}";
        PeriodChart.Children.Clear();
        PeriodChart.Visibility = showDays ? Visibility.Visible : Visibility.Collapsed;
        if (showDays)
        {
            double maximum = Math.Max(1, period.Days.Max(day => day.ElapsedMilliseconds));
            foreach (StudyDayTotal day in period.Days)
                PeriodChart.Children.Add(DayColumn(day, maximum, data.Today));
        }

        SubjectTime.Children.Clear();
        foreach (StudySubjectTotal subject in period.Subjects)
        {
            string name = SubjectName(data, subject.SubjectId);
            string amount = $"{StudyDuration(subject.ElapsedMilliseconds)} · {ShareText(subject.Share)}";
            var labels = new DockPanel();
            TextBlock value = Body(amount);
            value.Foreground = (Brush)FindResource("PanelAccent");
            value.Margin = new Thickness(8, 2, 0, 2);
            DockPanel.SetDock(value, Dock.Right);
            labels.Children.Add(value);
            labels.Children.Add(Body(name));
            var row = new StackPanel();
            row.Children.Add(labels);
            var bar = StudyBar(subject.Share, 1);
            bar.Height = 4;
            bar.Margin = new Thickness(0, 5, 0, 2);
            row.Children.Add(bar);

            var button = new Button
            {
                Content = row, HorizontalContentAlignment = HorizontalAlignment.Stretch, MinHeight = 44,
                Background = (Brush)FindResource("StreetNav"), Margin = new Thickness(0, 0, 0, 6),
                ToolTip = $"View sessions for {name}"
            };
            AutomationProperties.SetName(button, $"{name}, {amount}. View sessions");
            button.Click += (_, _) => ShowHistory(new(period.Start, period.End, MatchSubject: true, SubjectId: subject.SubjectId));
            SubjectTime.Children.Add(button);
        }
        if (period.Subjects.Count == 0)
            SubjectTime.Children.Add(Muted("No saved sessions in this period."));
    }

    private Button DayColumn(StudyDayTotal day, double maximum, DateOnly today)
    {
        var column = new StackPanel();
        column.Children.Add(new TextBlock
        {
            Text = Text.Clock(day.ElapsedMilliseconds), FontSize = 11, TextAlignment = TextAlignment.Center
        });
        var bar = StudyBar(day.ElapsedMilliseconds, maximum);
        bar.Orientation = Orientation.Vertical;
        bar.Height = 53;
        bar.Width = 12;
        bar.Margin = new Thickness(0, 4, 0, 4);
        column.Children.Add(bar);
        column.Children.Add(new TextBlock
        {
            Text = DisplayDate(day.Day, "ddd"), FontSize = 12, TextAlignment = TextAlignment.Center,
            Foreground = (Brush)FindResource(day.Day == today ? "PanelAccent" : "PanelMuted")
        });

        string label = $"{DisplayDate(day.Day, "dddd, MMMM d, yyyy")} · {StudyDuration(day.ElapsedMilliseconds)}";
        var button = new Button
        {
            Content = column, Background = (Brush)FindResource("CityInset"), IsEnabled = day.Day <= today,
            Padding = new Thickness(2, 6, 2, 6), Margin = new Thickness(0, 0, 4, 0), ToolTip = label
        };
        AutomationProperties.SetName(button, $"{label}. View sessions");
        button.Click += (_, _) => ShowHistory(new(day.Day, day.Day));
        return button;
    }

    private ProgressBar StudyBar(double value, double maximum) => new()
    {
        Maximum = maximum, Value = value, IsHitTestVisible = false,
        Foreground = (Brush)FindResource("PanelAccent"), Background = (Brush)FindResource("PanelSurface")
    };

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
            : StudyDuration(entry.ElapsedMilliseconds);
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
        var editor = new StudyEditor(owner, subject is null ? "Add subject" : "Rename subject");
        TextBox name = editor.TextField("Subject name", subject?.Name ?? "", 60);
        if (editor.Edit(game, () => new SaveStudySubject(name.Text, subject?.Id)))
            _ = Refresh();
    }

    private void EditTask(StudyTask? task, StudySubject? initialSubject)
    {
        if (dashboard is not { } data || data.Subjects.Count == 0)
            return;
        var editor = new StudyEditor(owner, task is null ? "Add task or goal" : "Edit task or goal");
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
        var editor = new StudyEditor(owner, entry is null ? "Log study time" : "Edit study session");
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
        var editor = new StudyEditor(owner, "Edit weekly goal");
        TextBox target = editor.TextField("Minutes per week (Monday through Sunday)",
            data.WeeklyTargetMinutes.ToString(CultureInfo.CurrentCulture), 5);
        if (editor.Edit(game, () => TryMinutes(target, out int? minutes) && minutes is { } value ?
            new SetWeeklyStudyTarget(value) : null))
            _ = Refresh();
    }

    public void OpenStudyTimer(StudyTask? task = null)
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

    private void OnClearHistoryFilter(object sender, RoutedEventArgs args) => ShowHistory(null);

    private void ShowHistory(StudyHistoryFilter? filter)
    {
        Pages.SelectedItem = HistoryTab;
        HistoryTab.Focus();
        if (historyFilter == filter)
            return;
        historyFilter = filter;
        historyCursor = null;
        historyRows.Clear();
        UpdateHistoryPresentation(loading: true);
        _ = Refresh();
    }

    private void UpdateHistoryPresentation(bool loading = false)
    {
        HistoryFilterBanner.Visibility = historyFilter is null ? Visibility.Collapsed : Visibility.Visible;
        if (historyFilter is { } filter)
        {
            string dates = DateRange(filter.Start, filter.End);
            HistoryFilterText.Text = filter.MatchSubject && dashboard is { } data
                ? $"{SubjectName(data, filter.SubjectId)} · {dates}" : dates;
        }
        EmptyHistory.Text = loading ? "Loading sessions…" : historyFilter is not null
            ? "No saved sessions match this filter."
            : "Use the timer or log time from a study session you’ve already done.";
        EmptyHistory.Visibility = historyRows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        SessionHistory.Visibility = historyRows.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        MoreHistory.Visibility = historyCursor is not null ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void OnMoreHistory(object sender, RoutedEventArgs args)
    {
        if (loadingHistory || refreshing || dashboard is not { } data || historyCursor is not { } cursor)
            return;
        StudyHistoryFilter? filter = historyFilter;
        loadingHistory = true;
        MoreHistory.IsEnabled = false;
        try
        {
            StudyHistoryPage page = await game.StudyHistoryAsync(cursor, HistoryPageSize, filter);
            if (closed || !IsVisible || !ReferenceEquals(dashboard, data) || historyFilter != filter || historyCursor != cursor)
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

    private static string DateRange(DateOnly start, DateOnly end) => start == end
        ? DisplayDate(start, "dddd, MMM d, yyyy")
        : $"{DisplayDate(start, start.Year == end.Year ? "MMM d" : "MMM d, yyyy")} – {DisplayDate(end, "MMM d, yyyy")}";

    private static string ShareText(double share) => share switch
    {
        > 0 and < 0.001 => $"<{0.001:0.#%}",
        > 0.999 and < 1 => $">{0.999:0.#%}",
        _ => $"{share:0.#%}"
    };

    private static string Plural(int count, string word) => count == 1 ? word : word + "s";

    private static string StudyDuration(long milliseconds) => Duration(milliseconds / 60_000, milliseconds > 0);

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
