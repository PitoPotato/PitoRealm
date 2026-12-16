using Avalonia.Controls;
using Avalonia.Platform.Storage;
using PitoRealm.Core;

namespace PitoRealm.Portable;

internal sealed partial class MainWindow
{
    private StudyDashboard study = null!;
    private StackPanel? historyEntries;
    private Button? loadMore;
    private StudyHistoryCursor? historyCursor;

    private void RefreshStudy()
    {
        study = engine.GetStudyDashboard();
        studyRevision = study.Revision;
        studyDay = study.Today;
        string? subject = city.ActiveFocus is { } focus ? focus.StudySubjectId : SelectedId(FocusSubject);
        string? task = city.ActiveFocus is { } active ? active.StudyTaskId : SelectedId(FocusTask);
        changingStudyChoices = true;
        try
        {
            SetOptions(FocusSubject, "No subject", SubjectOptions(), subject);
            SetOptions(FocusTask, "No task", TaskOptions(SelectedId(FocusSubject)), task);
        }
        finally
        {
            changingStudyChoices = false;
        }

        RenderProgress();
        RenderPlan();
        RenderHistory();
    }

    private void FillTaskChoices()
    {
        changingStudyChoices = true;
        try
        {
            SetOptions(FocusTask, "No task", TaskOptions(SelectedId(FocusSubject)), SelectedId(FocusTask));
        }
        finally
        {
            changingStudyChoices = false;
        }
    }

    private void RenderProgress()
    {
        ProgressPanel.Children.Clear();
        ProgressPanel.Children.Add(Text("Study progress", "heading"));
        ProgressPanel.Children.Add(Text($"{study.Streak.TodayMinutes:N0} min today · {study.Streak.Current} day streak"));
        ProgressPanel.Children.Add(Text($"{study.WeekMinutes:N0} / {study.WeeklyTargetMinutes:N0} min this week"));
        ProgressPanel.Children.Add(new ProgressBar
        {
            Minimum = 0, Maximum = Math.Max(1, study.WeeklyTargetMinutes), Value = study.WeekMinutes,
            Height = 8
        });
        ProgressPanel.Children.Add(Text($"Best: {study.Streak.Best} days · Freeze cards: {study.Streak.FreezeCards}", "muted"));

        ComboBox period = new()
        {
            ItemsSource = new[] { "Today", "Last 7 days", "This week", "Last 30 days" },
            SelectedIndex = 1
        };
        var totals = new StackPanel { Spacing = 5 };
        period.SelectionChanged += (_, _) => DrawTotals();
        ProgressPanel.Children.Add(period);
        ProgressPanel.Children.Add(totals);
        DrawTotals();

        void DrawTotals()
        {
            totals.Children.Clear();
            StudyPeriod? stats = period.SelectedIndex switch
            {
                0 => study.TodayPeriod, 2 => study.CalendarWeek, 3 => study.LastThirtyDays, _ => study.LastSevenDays
            };
            if (stats is null) return;
            totals.Children.Add(Text($"{stats.ElapsedMilliseconds / 60_000:N0} min · {stats.SessionCount:N0} sessions"));
            foreach (StudySubjectTotal total in stats.Subjects)
                totals.Children.Add(Text($"{SubjectName(total.SubjectId)} · {total.ElapsedMilliseconds / 60_000:N0} min", "muted"));
        }
    }

    private void RenderPlan()
    {
        PlanPanel.Children.Clear();
        var chooseSubject = Select("New subject", SubjectOptions());
        var name = new TextBox { PlaceholderText = "Subject name", MinWidth = 205 };
        chooseSubject.SelectionChanged += (_, _) =>
            name.Text = study.Subjects.FirstOrDefault(subject => subject.Id == SelectedId(chooseSubject))?.Name ?? "";
        PlanPanel.Children.Add(Card(Text("Subjects", "heading"), Actions(chooseSubject, name,
            Button("Save subject", () => Run(new SaveStudySubject(name.Text ?? "", SelectedId(chooseSubject))), gold: true))));

        var taskSubject = Select("Choose a subject", SubjectOptions());
        var taskChoice = Select("New task", study.Tasks.Select(item => new Option(item.Task.Id, item.Task.Title)));
        var title = new TextBox { PlaceholderText = "Task title", MinWidth = 205 };
        var target = Number(0, 0, 100_000);
        var due = new CalendarDatePicker { PlaceholderText = "Optional due date" };
        taskChoice.SelectionChanged += (_, _) =>
        {
            StudyTask? task = study.Tasks.FirstOrDefault(item => item.Task.Id == SelectedId(taskChoice))?.Task;
            title.Text = task?.Title ?? "";
            taskSubject.SelectedItem = taskSubject.Items.OfType<Option>().FirstOrDefault(option => option.Id == task?.SubjectId);
            due.SelectedDate = task?.DueOn?.ToDateTime(TimeOnly.MinValue);
            target.Value = task?.TargetMinutes ?? 0;
        };

        var taskForm = Stack(8, default, Text("Tasks", "heading"), Actions(taskChoice, title, taskSubject),
            Actions(due, Text("Target minutes (0 = no target)"), target, Button("Save task", () =>
            {
                string? subject = SelectedId(taskSubject);
                if (subject is null)
                {
                    StatusText.Text = "Choose a subject for the task.";
                    return;
                }
                int minutes = (int)(target.Value ?? 0);
                Run(new SaveStudyTask(title.Text ?? "", subject, due.SelectedDate is { } date ? DateOnly.FromDateTime(date) : null,
                    minutes == 0 ? null : minutes, SelectedId(taskChoice)));
            }, gold: true)));
        foreach (StudyTaskProgress item in study.Tasks)
        {
            StudyTask task = item.Task;
            string targetText = task.TargetMinutes is { } limit ? $" / {limit:N0} min" : " min";
            string deadline = task.DueOn is { } day ? $" · Due {day:d}" : "";
            string today = item.RemainingTodayMinutes is int minutes ? $" · {minutes} min left today" : "";
            taskForm.Children.Add(Actions(Text($"{task.Title} · {SubjectName(task.SubjectId)} · {item.Minutes:N0}{targetText}{deadline}{today}"),
                Button(task.CompletedOn is null ? "Mark done" : "Reopen", () =>
                    Run(new SetStudyTaskDone(task.Id, task.CompletedOn is null)))));
        }
        PlanPanel.Children.Add(Card(taskForm));

        var weekly = Number(study.WeeklyTargetMinutes, 1, 10_080);
        PlanPanel.Children.Add(Card(Text("Weekly goal", "heading"),
            Actions(weekly, Text("minutes"), Button("Save goal", () => Run(new SetWeeklyStudyTarget((int)(weekly.Value ?? 150)))))));
    }

    private void RenderHistory()
    {
        HistoryPanel.Children.Clear();
        var day = new CalendarDatePicker { SelectedDate = study.Today.ToDateTime(TimeOnly.MinValue) };
        var duration = Number(30, 1, 1440);
        var note = new TextBox { PlaceholderText = "Optional note", MinWidth = 180 };
        ComboBox subject = Select("No subject", SubjectOptions());
        ComboBox task = Select("No task", []);
        subject.SelectionChanged += (_, _) => SetOptions(task, "No task", TaskOptions(SelectedId(subject)));
        HistoryPanel.Children.Add(Card(Text("Log study time", "heading"),
            Text("Manual entries appear in progress and history."),
            Actions(day, duration, Text("minutes"), subject, task, note, Button("Log session", () =>
            {
                if (day.SelectedDate is not { } date)
                {
                    StatusText.Text = "Choose the study date.";
                    return;
                }

                Run(new LogStudy(DateOnly.FromDateTime(date), (int)(duration.Value ?? 30), SelectedId(subject), SelectedId(task), note.Text));
            }, gold: true))));

        historyEntries = new StackPanel { Spacing = 7 };
        historyCursor = study.HistoryCursor;
        loadMore = Button("Load older sessions", () =>
        {
            if (historyCursor is not { } cursor) return;
            StudyHistoryPage page = engine.GetStudyHistory(cursor);
            AppendHistory(page.Entries);
            historyCursor = page.Next;
            loadMore!.IsVisible = historyCursor is not null;
        });
        loadMore.IsVisible = historyCursor is not null;
        AppendHistory(study.History);
        HistoryPanel.Children.Add(Card(Text("Sessions", "heading"), historyEntries, loadMore));
    }

    private void AppendHistory(IReadOnlyList<StudyEntry> entries)
    {
        if (entries.Count == 0 && historyEntries!.Children.Count == 0)
            historyEntries.Children.Add(Text("No study sessions yet.", "muted"));
        foreach (StudyEntry entry in entries)
        {
            string task = study.Tasks.FirstOrDefault(item => item.Task.Id == entry.TaskId)?.Task.Title ?? "";
            string details = $"{entry.Day:d} · {Clock(entry.ElapsedMilliseconds)} · {SubjectName(entry.SubjectId)} · {entry.Source}";
            if (task.Length > 0) details += $" · {task}";
            if (entry.Note.Length > 0) details += $"\n{entry.Note}";
            if (entry.TimerSummary is { } summary)
                details += $"\nBreak {Clock(summary.BreakMilliseconds)} · Reward {Price(summary.RewardCoins)}";
            historyEntries!.Children.Add(Actions(Text(details), Button("Edit…", async () => await EditHistory(entry))));
        }
    }

    private async Task EditHistory(StudyEntry entry)
    {
        ComboBox subject = Select("No subject", SubjectOptions(), entry.SubjectId);
        ComboBox task = Select("No task", TaskOptions(SelectedId(subject), entry.TaskId), entry.TaskId);
        subject.SelectionChanged += (_, _) =>
            SetOptions(task, "No task", TaskOptions(SelectedId(subject), entry.TaskId));
        var note = new TextBox { Text = entry.Note, PlaceholderText = "Note" };
        var dialog = new Window
        {
            Title = "Edit study session",
            Width = 430,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        dialog.Content = Stack(10, new Avalonia.Thickness(18), subject, task, note,
            Actions(Button("Save", () => dialog.Close(true), gold: true), Button("Cancel", () => dialog.Close(false))));
        if (await dialog.ShowDialog<bool>(this))
            Run(new UpdateStudyEntry(entry.Id, SelectedId(subject), SelectedId(task), note.Text));
    }

    private void BuildSettings()
    {
        StudyBreakSettings current = city.BreakSettings ?? StudyBreakSettings.Default;
        var mode = new ComboBox { ItemsSource = new[] { "Automatic breaks", "Accumulate break time" }, SelectedIndex = (int)current.Mode };
        var work = Number(current.StudyMinutes, 1, StudyBreakSettings.MaxStudyMinutes);
        var rest = Number(current.BreakMinutes, 1, StudyBreakSettings.MaxBreakMinutes);
        var wait = new CheckBox { Content = "Wait for me to resume after a break", IsChecked = current.WaitForResume };
        SettingsPanel.Children.Add(Card(Text("Study breaks", "heading"), mode, Actions(Text("Study minutes"), work, Text("Break minutes"), rest),
            wait, Button("Save break settings", () =>
            {
                var updated = current with { Mode = (StudyBreakMode)mode.SelectedIndex, StudyMinutes = (int)(work.Value ?? 45),
                    BreakMinutes = (int)(rest.Value ?? 15), WaitForResume = wait.IsChecked == true };
                if (Run(new ConfigureStudyBreaks(updated))) StatusText.Text = "Break settings saved.";
            }, gold: true)));

        SettingsPanel.Children.Add(Card(Text("City save", "heading"), new SelectableTextBlock
        {
            Text = launch.Engine.DatabasePath,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap
        }, Button("Export backup…", async () =>
        {
            try
            {
                IStorageFile? file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = "Export city backup",
                    SuggestedFileName = $"PitoRealm-{DateTime.Now:yyyy-MM-dd-HHmmss}.db",
                    DefaultExtension = "db",
                    FileTypeChoices = [new FilePickerFileType("PitoRealm city database") { Patterns = ["*.db"] }]
                });
                if (file is null || file.TryGetLocalPath() is not { } destination) return;
                engine.Backup(destination);
                StatusText.Text = $"Backup saved to {destination}.";
            }
            catch (Exception error)
            {
                StatusText.Text = error.Message;
            }
        })));
    }

    private sealed record Option(string? Id, string Name)
    {
        public override string ToString() => Name;
    }

    private IEnumerable<Option> SubjectOptions() => study.Subjects.Select(subject => new Option(subject.Id, subject.Name));

    private IEnumerable<Option> TaskOptions(string? subjectId, string? existingTask = null) => study.Tasks
        .Where(item => item.Task.SubjectId == subjectId && (item.Task.CompletedOn is null || item.Task.Id == existingTask))
        .Select(item => new Option(item.Task.Id, item.Task.Title));

    private string SubjectName(string? id) => study.Subjects.FirstOrDefault(subject => subject.Id == id)?.Name ?? "No subject";

    private static ComboBox Select(string placeholder, IEnumerable<Option> options, string? selectedId = null)
    {
        var box = new ComboBox { MinWidth = 156 };
        SetOptions(box, placeholder, options, selectedId);
        return box;
    }

    private static void SetOptions(ComboBox box, string placeholder, IEnumerable<Option> options, string? selectedId = null)
    {
        Option[] items = [new(null, placeholder), .. options];
        box.ItemsSource = items;
        box.SelectedItem = items.FirstOrDefault(option => option.Id == selectedId) ?? items[0];
    }

    private static string? SelectedId(ComboBox box) => (box.SelectedItem as Option)?.Id;

    private static NumericUpDown Number(decimal value, decimal min, decimal max) => new()
    {
        Value = value, Minimum = min, Maximum = max, FormatString = "0", Width = 106
    };
}
