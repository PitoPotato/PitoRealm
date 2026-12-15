# Current status of PitoRealm

## What does the Study table currently answer?

### Conclusion

**Progress** shows the total time by subject for the calendar week and has a column chart for each day. The part that can be upgraded immediately is choosing the period, reading the weight, comparing and opening the sessions behind a number.

### Compare source code

- **Study** has Today, Timer, Plan, Progress and History. Today shows total duration, number of completed tasks, weekly goal progress and streak. Plan manages subjects, tasks, deadlines and duration goals. Timer has countdown from 1–720 minutes, free timer, subject/job selection, Focus Guard, fixed or cumulative rest, early save and skip session. [StudyBoard.xaml](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml#L69), [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L117), [README.md](../../README.md#L83)
- **Progress** uses data from Monday to today, displaying 7 columns for the entire week, list of subjects sorted by duration with minutes/hours and streak marks. The next days column is 0. The duration interface now includes weekly goals and rows of subject names with duration. [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L182), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L114), [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L203)
- **History** has paged by pair `day, rowid`, shows date, source, subject, task, duration, notes and timer summary when available. Dialog box to add date/minute date, edit session dialog box to receive subjects/jobs/notes. [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L83), [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L294), [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L385)

### Inference for products

- Ask the question "What subjects do I spend time on?" in Progress. The three suggested options are **Today**, **Last 7 Days** and **This Week**. The first period uses local dates, the second period includes today and 6 days ago, and the third period uses the calendar week of the current target. Shows the start and end dates of the range for easy reading.
- Daily data supports date columns, totals by subjects and jobs, percentages, number of recorded sessions, period comparison, study heatmap by day, and filtering to review sessions. The default 150 minute goal is the total study week goal. Set weekly goals for each subject that needs to expand the model.

### Test scope

- Compare source code and existing test scenarios. The above behaviors were verified through the WPF thread and core, and the runtime interface was not opened in this survey.

## What data can be used for statistics?

### Conclusion

Periodic reports can be built from existing SQLite data. Most just need to expand the read query and interface. Session data is detailed enough to change the presentation while preserving the saved history.

### Compare source code

- `study_session` stores the ID, local date `yyyy-MM-dd`, actual duration in milliseconds, subject and job codes that can be empty, notes, source, streak review flag, and optionally `day_elapsed_ms`. There are indexes by date and by task. `study_timer_summary` can save countdown goal, rest duration, rest balance, bonus. `StudyEntry` gives date and duration, categories, sources, notes and summary. [SqliteStore.cs](../../src/PitoRealm.Core/SqliteStore.cs#L77), [SqliteStore.cs](../../src/PitoRealm.Core/SqliteStore.cs#L167), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L35), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L12)
- `Timer` is a saved or autocompleted session that has at least 1 ms of learning. `Manual` is a session that automatically enters the date and minutes from 1–1,440, and can be compensated. `Imported` is built from the old `focus_completed`, starting in the unclassified group. Make-up sessions and sessions imported from history are present for the total duration but streak bonuses are not considered. Abandoned or interrupted sessions only go into the city's event log. [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L133), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L260), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L11), [CityCommands.cs](../../src/PitoRealm.Core/CityCommands.cs#L142), [PitoRealmEngine.cs](../../src/PitoRealm.Core/PitoRealmEngine.cs#L48)
- `study_day_totals` holds the display total for Mini/Flame and the streak review total. `study_task_day` holds totals by job and date. The trigger handles the transcoding, while the subject density can now be read directly from `study_session` after any edits. Rename the subject, keep the ID, edit the subject/job/note code and increase the revision. Switching subjects from one end of the list updates the old session to only change subjects if the user reattaches the session. Column `subject_id` on the record is the source assigned by subject for synthesis. [SqliteStore.cs](../../src/PitoRealm.Core/SqliteStore.cs#L117), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L201), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L275), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L356), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L71)
- `StudyBoard.Refresh` calls `GameService.StudyDashboardAsync` then `PitoRealmEngine.GetStudyDashboard`. Board reloads when revision or local date changes. `StudyJournal.WeekTotals` has `GROUP BY day, subject_id`, holds ms in SQL and then divides it to the integer part when creating the minute DTO. `GetStudyHistory` uses cursor and SQLite transactions, now finds the entire history. [StudyBoard.xaml.cs](../../src/PitoRealm.Desktop/Panel/StudyBoard.xaml.cs#L60), [GameService.cs](../../src/PitoRealm.Desktop/GameService.cs#L200), [PitoRealmEngine.cs](../../src/PitoRealm.Core/PitoRealmEngine.cs#L220), [StudyJournal.cs](../../src/PitoRealm.Core/StudyJournal.cs#L114)

### Reasoning for deployment

- Extend query `WeekTotals` to sum by date range, keeping ms throughout until formatting. Calculate `% = subject milliseconds / total milliseconds in the selected period × 100`, including the **Uncategorized** group, clearly stated when no data is available. For example, 45 seconds per subject is still 50/50, even though `StudySubjectTime.Minutes` now pays 0 for each subject. Columns for each date, weight, and session list use the same scope and source. By default, all three sources are used, see Timer/Manual/Imported separately when needed.
- History's pagination query can receive the date range, subject code, or condition `IS NULL` for an unsorted group. Keep the order `(day, rowid)` and fix the session using the available stream. Clicking on a subject or date must open the entire condition matching session, even if it goes beyond the first page. Calculate data right from SQLite.
- Compare **the most recent 7 days** with the previous 7 days, showing the difference in duration and percentage points by subject. Today is an ongoing day. If the previous period had 0 ms then show the duration difference and omit the growth rate. Vacant days still contribute to the denominator of the “average daily” index.

### Data gap

- The model has one subject/task per session and text notes. Tags with multiple values, subject-specific goals, and goal change history require additional data if included in future versions. [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L12), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L111)

## How to handle timelines?

### Conclusion

Date reports should use Study's recorded date convention so that totals can be compared with History. Accurate attribution charts by hour or by continuous learning segment are another data requirement.

### Compare source code

- Timer assigns the entire session to the local date at the end of History, Progress and streak. Mini/Flame uses the portion after midnight and adds the learned portion of the session running on the snapshot. Test example: 40 minute session starts at 23:30 appears the next day and adds 40 minutes to the streak; Another 86-minute session past midnight only adds 45 minutes for the new day's Flame. [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L72), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L133), [PitoRealmEngine.cs](../../src/PitoRealm.Core/PitoRealmEngine.cs#L82), [StudyStreakRewards](../../tests/PitoRealm.Scenarios/Program.cs#L777), [StudyTimerDailyProgress](../../tests/PitoRealm.Scenarios/Program.cs#L854)
- Elapsed timer deducts time off, waiting for resume and time blocked by Focus Guard. The timer summary stores rest totals, the timer event log has `StartedAt`/`EndedAt`, however the data does not contain the interval/guard sequence or the saved hourly study duration. The hand-in session has a date and duration. [State.cs](../../src/PitoRealm.Core/State.cs#L143), [State.cs](../../src/PitoRealm.Core/State.cs#L164), [CityCommands.cs](../../src/PitoRealm.Core/CityCommands.cs#L156), [StudyTracking.cs](../../src/PitoRealm.Core/StudyTracking.cs#L260)

### Reasoning for deployment

- Example rules document for the original. The 23:30–00:10 Math session has 40 minutes of actual learning, so the History, date density table, and end date column all count as 40 minutes. Analytics counts when a session has been recorded, even if the Flame portion changes every second. This assignment keeps the old sessions and read input sessions consistent.
- A list of **sessions started at** can be added using the timer log when a timestamp pair is present, with hand-entered logs showing the date. If you need to heatmap **actual learning minutes to hours** or divide the day by actual learning time, the new version must save activity segments or duration segments in buckets at the time the timer runs. Using only the start/end time to add minutes to each hour will include rest or guard time in the chart.
- Check when deployed with sessions under one minute, overnight sessions, `Uncategorized`, edit subjects to change both table and filter history, enter offsets in total but separate from streak, empty days and dropped/interrupted sessions. The repo already has migration/reassign, paging, midnight and Study Timer. [ScenarioStudy](../../tests/PitoRealm.Scenarios/Program.cs#L15)

### Data gap

- The hourly heatmap sample will lack accurate data for an older historical portion. Existing timestamps are suitable for questions about start times or session intervals, but accurate time slot allocation requires a plan collected from the new session.
