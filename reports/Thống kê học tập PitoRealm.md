# PitoRealm Learning Statistics

> Historical research and design proposal from December 2026. Implementation details may have changed since this survey.

Prioritize upgrading **Study → Progress** to see **Today** and **last 7 days**, with total duration, weight of each subject and sessions that make up that number. PitoRealm has ranked subjects by duration in the calendar week. Saved sessions have enough data to add weights, graph by date, and filter history, working on old saves as well. Survey dated December 12, 2026 based on official documentation of eight applications and PitoRealm source code. Have not tested the applications in this survey.

## The timers often show the duration by period and by subject

| Application | Feature confirmed |
| --- | --- |
| Forest | Total time and habits by day, week, month. Allocate and filter sessions by label, with streak and forest history. [Forest](https://www.forestapp.cc/), [Google Play](https://play.google.com/store/apps/details?gl=US&hl=en_US&id=cc.forestapp) |
| Focus To-Do | Time ratio by project, daily/weekly/monthly calendar, time trend and completed tasks, focus span chart. [Focus To-Do](https://www.focustodo.cn/), [Google Play](https://play.google.com/store/apps/details?gl=us&hl=en&id=com.superelement.pomodoro) |
| Study Bunny | Monthly overview by subject color, weekly lesson blocks. Session offsets can be viewed, edited or entered in the weekly schedule. [Study Tracker](https://www.superbyte.site/tutorial) |
| Yeolpumta (YPT) | Record duration by subject, day/week/month, class schedule for the day, color by intensity and live ranking. [Google Play](https://play.google.com/store/apps/details?hl=en-GB&id=com.pallo.passiontimerscoped), [App Store](https://apps.apple.com/us/app/ypt-study-timer-tracker/id1441909643) |
| Focusmeter | Rank labels by duration, open from month to week and day, distribute by hour or day, target and export data. [Session Analytics](https://focusmeter.app/features/analytics.html), [Statistics Help](https://focusmeter.app/help/topics/statistics.html) |
| Clockify | Column by date, density chart by group and open a detailed report with the filter of the selected group. [Summary report](https://clockify.me/help/reports/summary-report) |
| Toggl Track | Periodic totals and filters, time-based columns, and expandable group tables. The total weight by label can exceed 100% when a session carries multiple labels. [Summary report](https://support.toggl.com/en-us/article/summary-report-1emjk2m/), [Toggl](https://docs.toggl.com/summary-report-in-toggl) |
| RescueTime | Sort portfolios by weight bar, compared to the previous period and hourly chart. Productivity score is based on tracked app and website data. [Dashboard](https://help.rescuetime.com/article/30-dashboard), [Understanding Your Data](https://help.rescuetime.com/article/461-understanding-your-data) |

Of the four learning timers, all four have a way to **group sessions** and **review by period or calendar**. Two patterns that apply directly to PitoRealm are Focus To-Do's project weighting and Clockify's opening filtered logs. Most documents only say “week” and lack details to determine whether it is a calendar week or seven sliding days. The seven-day sliding window is an exclusive proposal for PitoRealm. [Focus To-Do](https://www.focustodo.cn/), [Clockify](https://clockify.me/help/reports/summary-report)

## Progress can answer today what to learn the most

Progress currently has seven columns for each week, duration, and streak. History displays the source, subject, task, duration and notes, and allows you to add and edit session subjects. Upgrades should be in Progress. Clicking a subject or a day will open History with the corresponding filter. [Progress](../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L203), [History](../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L294), [Edit session](../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L385)

| Select period | Proposed rule | Main display |
| --- | --- | --- |
| Today | Date according to local time | Total duration, number of sessions saved and weight by subject |
| Last 7 days | Today and six days ago | With the same metrics, add seven columns by date and specific date range |
| This week | The calendar week starts Monday | Current weekly target progress |

For example **2 hours 30 minutes** includes Math **90 minutes · 60%**, English **45 minutes · 30%** and Uncategorized **15 minutes · 10%**. Use a descending horizontal bar list with subject names and numbers, so it can be read even when subjects have colors close together. Select Math to open the correct Math sessions of the currently viewed period. Selecting a date column opens that date's history.

## Calculation rules to compare with history

**Each session has a maximum of one core subject.** The denominator is the total duration of all sessions recorded in the period, including Uncategorized. Calculate density from milliseconds and then format minutes and percentages. The empty table displays “There are no sessions in this range”. Timer, Manual and Imported all contribute to the total and show the source in detail. Running sessions contribute to the report after the user saves or the timer completes itself. Sessions abandoned or interrupted before saving are only available in the city's event log. [Session structure](../src/PitoRealm.Core/SqliteStore.cs#L77), [Save timer session](../src/PitoRealm.Core/StudyTracking.cs#L133), [Save hand-entered session](../src/PitoRealm.Core/StudyTracking.cs#L260), [Import old history](../src/PitoRealm.Core/StudyJournal.cs#L11), [Cancel session](../src/PitoRealm.Core/CityCommands.cs#L142)

**Session date is the date recorded in History.** For example, a 40-minute session from 23:30 to 00:10 contributes a full 40 minutes to the end date, according to Progress's current convention. Mini Timer has its own daily progress calculation. Leverage query `StudyJournal.WeekTotals` to aggregate by date range and subject code, keeping milliseconds until display. Add date and subject code conditions to History's pagination query. [Current query](../src/PitoRealm.Core/StudyJournal.cs#L83), [Weekly total](../src/PitoRealm.Core/StudyJournal.cs#L114), [Midnight shift](../tests/PitoRealm.Scenarios/Program.cs#L777), [Mini Timer progress](../tests/PitoRealm.Scenarios/Program.cs#L854)

## Deployment order

| Priority | Scope and completion criteria |
| --- | --- |
| **1 · Attribute and view sessions** | Two new periods can be opened from Progress. Totals by date, totals by subject and filtered History match across all pages. Two 45-second sessions in different subjects for 50/50. Offset imports and import sessions are included in the total. Edit subjects and update immediately. Check for additional empty days, sessions past midnight, and abandoned sessions. |
| **2 · Trend and evenness** | Add the study heatmap by day, the number of days available and compare the two seven-day intervals that have ended, taking up to yesterday so that both are full days. For example, December 5–11 has 5 hours compared to 4 hours on November 28–December 4, a difference of +1 hour. When the previous period is 0, only the duration difference is shown. It is possible to add separate goals for each subject when users need to monitor balance. |
| **3 · Study rhythm of the day** | Save the actual study time according to each time frame or activity timer and then create a chart "When do you study the most?". There are now start/end markers and total rest duration, while rest and Focus Guard can be interspersed between sessions. The hand-in session only has a date and duration. When there is enough new data, the chart needs to clearly state from which day hourly statistics are available. [Timer status](../src/PitoRealm.Core/State.cs#L143), [Timer log](../src/PitoRealm.Core/CityCommands.cs#L156), [Hand input](../src/PitoRealm.Core/StudyTracking.cs#L260) |

Behind the personal statistics section is **exporting CSV by period**, reusing filters when needing to get data out, and **classrooms and rankings**, which require an account and a data sharing mechanism.
