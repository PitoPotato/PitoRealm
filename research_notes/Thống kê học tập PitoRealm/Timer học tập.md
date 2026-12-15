# Compare study timer apps

Document survey provided by the developer on December 12, 2026, including Forest, Focus To-Do, Study Bunny and Yeolpumta (YPT). Statements about specific operations are based on public descriptions.

## In which semester do users view and compare study time?

### Conclusion

The day, week and month appear clearly in the three apps. Study Bunny puts a monthly overview next to a detailed weekly schedule.

### Evidence

- **Forest** synthesizes focus time and habits by day, week, month and series of focus days. Virtual Forest History has weekly, monthly and yearly periods. [Forest FAQ](https://www.forestapp.cc/), [Forest on Google Play](https://play.google.com/store/apps/details?gl=US&hl=en_US&id=cc.forestapp)
- **Focus To-Do** reports total focus time, number of tasks completed, the trend of the two metrics, a Gantt chart of focus periods, and a calendar view of logged time by day, week, and month. The website confirms that you can view time and rates according to the project. [Focus To-Do](https://www.focustodo.cn/), [Focus To-Do on Google Play](https://play.google.com/store/apps/details?gl=us&hl=en&id=com.superelement.pomodoro)
- **Study Bunny** defaults to opening a horizontal bar month overview by subject color. Weekly mode presents study blocks by hour of the day, each block can be clicked on. The button in the overview allows opening the study data or changing the time scale of the chart. [Study Tracker Guide by SuperByte](https://www.superbyte.site/tutorial)
- **YPT** automatically saves sessions into statistics by subject, day, week and month. Daily planner puts sessions on a schedule with a to-do list. In statistics, more study time is represented by darker colors. [YPT on Google Play](https://play.google.com/store/apps/details?hl=en-GB&id=com.pallo.passiontimerscoped), [YPT on App Store](https://apps.apple.com/us/app/ypt-study-timer-tracker/id1441909643)

### Inference for PitoRealm

- Place the total duration of the same period right on the graph so that users can read the absolute magnitude before comparing the density. Use a timeline for a single day and a date column for multiple days. Both can open the same session list which helps explain the total.
- Specify **Last 7 days** and date range on the interface. When you need to compare the trend, compare it with the previous seven days according to the same local day rules and mark the current day as happening.

### Evidence gap

- Read sources often refer to days, weeks and months. They lack a specification to determine whether the application week is a seven-day calendar week, a calendar week, or what day it begins.

## How is session data classified and edited?

### Conclusion

Apps associate sessions with labels, subjects, or projects. Focus To-Do directly validates project-based time scaling. Study Bunny explains in detail how to set labels before the session and edit after the session.

### Evidence

- **Forest** lets you assign labels like Study, Work, Writing to sessions, filter reports by labels, and see time allocated between labels. Custom labeling FAQ is a Pro/Plus feature. [Forest FAQ](https://www.forestapp.cc/)
- **Focus To-Do** allows you to select tasks before clocking in, organize them into projects and view the time ratio between projects in the history section. [Focus To-Do](https://www.focustodo.cn/), [Focus To-Do on Google Play](https://play.google.com/store/apps/details?gl=us&hl=en&id=com.superelement.pomodoro)
- **Study Bunny** lets you choose color tags and subject names right in the timer settings. The tracker automatically records the duration using a timer. In week mode, users click on the block to edit color, start or end time, and can enter compensation if they forget to turn on the timer. The instructions specify a weekly mode for correcting data and a separate operation in the settings to subtract accidentally received coins. [Timer and Study Tracker Instructions by SuperByte](https://www.superbyte.site/tutorial)
- **YPT** measures hours by subject and saves every session automatically to statistics and planner. [YPT on Google Play](https://play.google.com/store/apps/details?hl=en-GB&id=com.pallo.passiontimerscoped)

### Inference for PitoRealm

- An optional main subject for each session, keeping constant color on timer, date column and diary. Supports reselecting the most recent subject and changing session subjects right from the log so users can group gradually.
- Arrange subjects by decreasing duration, each row displays name, number of minutes/hours and percentage. The denominator is the eligible study time for the correct term, including the **Unclassified** row. For example, 150 minutes includes Math 90 minutes (60%), English 45 minutes (30%), and Uncategorized 15 minutes (10%). Click on a row to see the sessions that contributed to that number.
- If you do the compensation input feature, specify the session source as manual input and keep the timer's bonus transaction independent. In case you only need to edit subjects, you can support the feature of editing duration or compensating in advance.

### Evidence gap

- Description Forest and YPT confirm duration grouping by subject/label. The official sources I read lack details to draw conclusions about the percentage formula, donut charts, aborted sessions, or the multi-label rule of each app.

## How does statistics motivate and help reading rhythm?

### Conclusion

Forest shows the sequence and results visually. YPT uses color, schedule, and social comparison. These modes answer different questions about attribution, learning rhythm, and maintaining habits.

### Evidence

- **Forest** now focuses each session into a tree, with a Forest Timeline, streaks, daily/monthly challenges, shared focus rooms, and leaderboards. [Forest FAQ](https://www.forestapp.cc/), [Forest on Google Play](https://play.google.com/store/apps/details?gl=US&hl=en_US&id=cc.forestapp)
- **YPT** displays the level of study time through color intensity, has a group to view the status/study activities of friends and a live ranking by group of study subjects. [YPT on App Store](https://apps.apple.com/us/app/ypt-study-timer-tracker/id1441909643)
- **Study Bunny** places the Tracker next to the coin system to buy items for the rabbit. Weekly mode shows actual class hours by subject color. [Study Bunny by SuperByte](https://www.superbyte.site/about), [Study Tracker Guide by SuperByte](https://www.superbyte.site/tutorial)

### Inference for PitoRealm

- Use the existing city and streak as context. Use the total duration, most subjects, and number of days in class to quickly read, then open by day or by subject to find a specific session.
- After allocating by subject has enough data, try the daily study heatmap for regularity and the time frame of the day for study rhythm. Show exact minutes and subject names alongside colors so the information remains readable when colors are hard to distinguish. Describe the observation according to the recorded duration, for example **You studied the most at 7–9pm in the last 30 days**.
- Classrooms and leaderboards serve social dynamics. Lower priority is given to individual tracking requests because of the need for user identification and data sharing.

### Evidence gap

- Color intensity at YPT is confirmed. The description is not sufficient to specify the hour × day grid structure, color threshold, or how to normalize each period.
- The Forest Challenge and YPT ratings confirm motivational ways. The literature survey did not measure the impact on grades or quality of learning.
