# Advanced statistics in the time measurement app

Collation of official documentation of Focusmeter, Clockify, Toggl and RescueTime on 12/12/2026. Scope is the published behavior in the documentation and design inference for PitoRealm.

## How do users find the groups that take up the most time?

### Conclusion

Focusmeter and RescueTime give two direct examples of grouping by duration. Clockify and Toggl add operations from aggregate to individual records and weighting rules.

### Results have sources

- **Focusmeter** sorts tags by time, displays the top 5 tags, and separates focus time from rest time in tag statistics. The Pro version expands the list, filters deep by a tag, and selects a custom date range. Tags can be stored to be hidden from the selector and remain visible in the history. [Session Tags](https://focusmeter.app/features/session-tags.html), [Session Analytics](https://focusmeter.app/features/analytics.html).
- **Clockify** displays totals by day in columns and broken down by project, tag or other criteria in pie charts. You can expand subgroups in a table or click a group to open a detailed report with the corresponding filter. The picker has built-in landmarks, optional ranges, back/forward buttons, and a filter for records missing tags. [Summary report](https://clockify.me/help/reports/summary-report), [Filter reports](https://clockify.me/help/reports/filtering-reports).
- **Toggl Track** presents total duration, period columns, density charts, and a sortable, open subgroup table. Toggl's Summary documentation explains that percentages use the sum of the range and filter being viewed. If grouping by tag and a record has many tags, the record appears in each tag so the total proportion of rows can exceed 100%. [Toggl Track Summary Report](https://support.toggl.com/en-us/article/summary-report-1emjk2m/), [Toggl Summary Report](https://docs.toggl.com/summary-report-in-toggl).
- **RescueTime** sets the recorded duration and category structure on the same dashboard. Each category has a bar representing its density, ranked from largest to smallest. Users can open detailed activity data from total time. [Your Dashboard](https://help.rescuetime.com/article/30-dashboard), [Navigating the RescueTime Website](https://help.rescuetime.com/article/455-navigating-the-rescuetime-website).

### Inference for PitoRealm

- Use one core subject per session so that the sections add up to 100%. Calculate `% = subject study time / total study time in the period` with row **Unattached** for unclassified session. Keep the unrounded time until displayed. When the sum is 0, display empty status.
- The horizontal bar with name, duration and percentage is easy to read when there are many subjects. Click subject to open filtered history for the correct date range. If the **Other** group appears on the chart to save space, the full subject list can still be opened.

### Space

- The above sources are sufficient to describe behavior but lack data on usage of each chart type or user learning effectiveness.

## How does the App show changes according to periods and habits?

### Conclusion

RescueTime is the clearest example of change from the previous period. Focusmeter allows you to drill down from the total month to daily history and see the distribution by hour and day.

### Results have sources

- **RescueTime** opens today by default, can be changed to week/month/year. The total period box shows the difference compared to the previous period. The detailed section has distribution by hour of the day, category trends over weeks and goals. [Your Dashboard](https://help.rescuetime.com/article/30-dashboard).
- **Focusmeter** has day/week/month totals, month → week → day operations, hour/day graph and streak. In the day, the 24-hour cycle shows the hours and length of each activity, with a detailed timeline. Study minute target dates are marked on the calendar and have a completion rate. [Session Analytics](https://focusmeter.app/features/analytics.html), [Statistics Help](https://focusmeter.app/help/topics/statistics.html).
- **Toggl Track** has preset ranges such as today, yesterday, this week and longer ranges, supporting custom date range and backward/forward while maintaining filtering. [Selecting a Date Range](https://community.toggl.com/t/selecting-a-date-range/54).

### Inference for PitoRealm

- For **last 7 days**, displays total, minute difference from previous 7 days and 7 columns by day. The ongoing date comparison policy should be clear from the UI. You can take up to the same local time at the end of the two intervals to compare the same length. For **Today**, use the label “compared to the same time yesterday”. If the previous period is 0, use the minute difference and omit the % growth rate.
- When there are enough samples, present **maximum class times** or a time × hour table based on minutes recorded. Just take this as a description of the habit. If the data only has a start and duration, it is necessary to determine how to distribute sessions past midnight and sessions with pauses before calling it accurate hourly history.

### Space

- RescueTime confirmed that there is a comparison with the previous period. Public documents have not specifically stated how to match the cutoff time of the current period. The same is now recommended for PitoRealm.

## Which features only need timer data?

### Conclusion

Duration, subject weight, trends, filtered history and session output can all be built from timer records. Distraction app ratings and RescueTime-style productivity scores require different activity data.

### Results have sources

- **Focusmeter** keeps data on the device, works offline, and exports sessions to CSV or JSON from Settings. Timeline allows adding, editing and deleting records with start time, end time, duration and tags. [Session Analytics](https://focusmeter.app/features/analytics.html), [Statistics Help](https://focusmeter.app/help/topics/statistics.html).
- **Clockify** exports filtered reports as PDF, CSV or Excel. CSV and Excel require a paid plan according to current policies. [Filter reports](https://clockify.me/help/reports/filtering-reports), [Updates to Clockify Free Plan](https://clockify.me/help/administration/billing/updates-to-clockify-free-plan).
- **RescueTime** assigns tracked apps and websites to groups and productivity levels. This data feeds into the top performing list and Productivity Pulse score. [Navigating the RescueTime Website](https://help.rescuetime.com/article/455-navigating-the-rescuetime-website), [Understanding Your Data](https://help.rescuetime.com/article/461-understanding-your-data).

### Inference for PitoRealm

- The first version can use saved time, session status and subjects to answer **how long to study, what subjects to focus on, what changes, what sessions the numbers come from**. CSV by range, target by subject and time frame analysis can be added once the statistics viewing flow has stabilized.
- To evaluate distraction or learning quality, it is necessary to define separate indicators and signals. The session completion indicator is a behavioral signal of the timer. It helps when called by its correct name.

### Space

- The public research scope has not tested the installation, so the description is based on documents and cases with direct sources.
