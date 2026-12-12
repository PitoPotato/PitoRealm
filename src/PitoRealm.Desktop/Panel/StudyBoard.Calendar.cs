using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using PitoRealm.Core;

namespace PitoRealm.Desktop.Panel;

internal sealed partial class StudyBoard
{
    private const int CalendarLabelWidth = 34;
    private const int DaysPerWeek = 7;
    private static readonly (long MinimumMilliseconds, string BrushKey, string Label)[] CalendarLevels =
    [
        (0, "PanelSurface", "0 min"),
        (1, "StudyCalendarLevel1", "<30 min"),
        (30 * 60_000L, "StudyCalendarLevel2", "30–59 min"),
        (60 * 60_000L, "StudyCalendarLevel3", "60–119 min"),
        (120 * 60_000L, "PanelAccent", "120+ min")
    ];

    private IReadOnlyList<StudyDayTotal> renderedCalendarDays = [];
    private Button[] calendarCells = [];

    private void RenderStudyCalendar(IReadOnlyList<StudyDayTotal> days)
    {
        if (days.Count == 0)
            return;

        bool datesChanged = renderedCalendarDays.Count != days.Count || renderedCalendarDays[0].Day != days[0].Day;
        if (datesChanged)
        {
            StudyCalendarDates.Text = DateRange(days[0].Day, days[^1].Day);
            BuildStudyCalendar(days);
        }

        for (int index = 0; index < days.Count; index++)
        {
            StudyDayTotal day = days[index];
            if (!datesChanged && day == renderedCalendarDays[index])
                continue;
            long elapsed = day.ElapsedMilliseconds;
            var level = CalendarLevels.Last(level => elapsed >= level.MinimumMilliseconds);
            Button cell = calendarCells[index];
            cell.Background = (Brush)FindResource(level.BrushKey);
            string duration = elapsed is >= 1000 and < 60_000 ? $"{elapsed / 1000} sec" : StudyDuration(elapsed);
            string label = $"{DisplayDate(day.Day, "dddd, MMM d, yyyy")} · {duration}";
            cell.ToolTip = label;
            AutomationProperties.SetName(cell, label);
        }
        renderedCalendarDays = days;
    }

    private void BuildStudyCalendar(IReadOnlyList<StudyDayTotal> days)
    {
        Grid grid = StudyCalendarGrid;
        grid.Children.Clear();
        grid.ColumnDefinitions.Clear();
        grid.RowDefinitions.Clear();
        int startOffset = CalendarWeekday(days[0].Day.DayOfWeek);
        int totalWeeks = (days.Count + startOffset + DaysPerWeek - 1) / DaysPerWeek;
        grid.ColumnDefinitions.Add(new() { Width = new GridLength(CalendarLabelWidth) });
        for (int week = 0; week < totalWeeks; week++)
            grid.ColumnDefinitions.Add(new() { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new() { Height = new GridLength(18) });
        for (int weekday = 0; weekday < DaysPerWeek; weekday++)
            grid.RowDefinitions.Add(new());
        SizeStudyCalendarRows(grid.ActualWidth);

        var weekdayNames = CultureInfo.CurrentUICulture.DateTimeFormat;
        foreach (DayOfWeek weekday in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday })
        {
            TextBlock label = CalendarLabel(weekdayNames.GetAbbreviatedDayName(weekday));
            Grid.SetRow(label, CalendarWeekday(weekday) + 1);
            grid.Children.Add(label);
        }

        calendarCells = new Button[days.Count];
        var cellStyle = (Style)FindResource("StudyCalendarDay");
        for (int index = 0; index < days.Count; index++)
        {
            DateOnly day = days[index].Day;
            int offset = startOffset + index;
            int week = offset / DaysPerWeek;
            if (index == 0 || day.Day == 1)
                AddCalendarMonth(day, offset, week, totalWeeks);

            bool today = index == days.Count - 1;
            var cell = new Button { Style = cellStyle, TabIndex = today ? 0 : index + 1 };
            if (today)
                cell.BorderBrush = (Brush)FindResource("PanelText");
            cell.Click += (_, _) => ShowHistory(new(day, day));
            Grid.SetRow(cell, offset % DaysPerWeek + 1);
            Grid.SetColumn(cell, week + 1);
            grid.Children.Add(cell);
            calendarCells[index] = cell;
        }

        if (StudyCalendarLegend.Children.Count == 0)
        {
            foreach (var level in CalendarLevels)
            {
                var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(9, 0, 0, 0) };
                item.Children.Add(new Border
                {
                    Background = (Brush)FindResource(level.BrushKey), CornerRadius = new CornerRadius(2),
                    Width = 9, Height = 9, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0)
                });
                item.Children.Add(CalendarLabel(level.Label));
                StudyCalendarLegend.Children.Add(item);
            }
        }
    }

    private void AddCalendarMonth(DateOnly day, int offset, int week, int totalWeeks)
    {
        int daysToNextMonth = DateTime.DaysInMonth(day.Year, day.Month) - day.Day + 1;
        int span = Math.Min(totalWeeks, (offset + daysToNextMonth) / DaysPerWeek) - week;
        // A partial month still has day cells and tooltips when there is no room for its heading.
        if (span < 3)
            return;
        TextBlock label = CalendarLabel(DisplayDate(day, "MMM"));
        label.ToolTip = DisplayDate(day, "MMMM yyyy");
        Grid.SetColumn(label, week + 1);
        Grid.SetColumnSpan(label, span);
        StudyCalendarGrid.Children.Add(label);
    }

    private void OnStudyCalendarSizeChanged(object sender, SizeChangedEventArgs args)
    {
        if (args.WidthChanged)
            SizeStudyCalendarRows(args.NewSize.Width);
    }

    private void SizeStudyCalendarRows(double width)
    {
        int weeks = StudyCalendarGrid.ColumnDefinitions.Count - 1;
        if (weeks < 1)
            return;
        var height = new GridLength(Math.Clamp((width - CalendarLabelWidth) / weeks, 12, 17));
        for (int row = 1; row < StudyCalendarGrid.RowDefinitions.Count; row++)
            StudyCalendarGrid.RowDefinitions[row].Height = height;
    }

    private TextBlock CalendarLabel(string text) => new()
    {
        Text = text, Foreground = (Brush)FindResource("PanelMuted"), FontSize = 10,
        VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
    };

    private static int CalendarWeekday(DayOfWeek day) => ((int)day + DaysPerWeek - 1) % DaysPerWeek;
}
