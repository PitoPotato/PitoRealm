using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace PitoRealm.Core;

internal static class StudyJournal
{
    private const long Minute = 60_000;

    internal sealed record DailySubjectTotal(DateOnly Day, string? SubjectId, long ElapsedMilliseconds, long SessionCount);

    public static void Import(ChangeSet changes)
    {
        using SqliteCommand command = changes.Command("""
            SELECT at_ms, payload FROM history WHERE event_type = 'focus_completed' ORDER BY sequence;
            """);
        var entries = new List<StudyEntry>();
        using (SqliteDataReader rows = command.ExecuteReader())
        {
            while (rows.Read())
            {
                FocusView? focus = JsonSerializer.Deserialize<FocusView>(rows.GetString(1), SqliteStore.Json);
                if (focus is null || string.IsNullOrWhiteSpace(focus.Id) || focus.ElapsedMilliseconds <= 0)
                    continue;
                DateTimeOffset at = focus.EndedAt ?? DateTimeOffset.FromUnixTimeMilliseconds(rows.GetInt64(0));
                entries.Add(new(focus.Id, StudyRules.LocalDay(at), focus.ElapsedMilliseconds, null, null, "", StudySource.Imported)
                {
                    TimerSummary = focus.TimerSummary
                });
            }
        }
        foreach (StudyEntry entry in entries)
            Insert(changes, entry, streakEligible: false);
    }

    /// <summary>Separates a session's id from the number of a later part, for sessions that switched subjects.</summary>
    public const char PartSeparator = '~';

    public static void Insert(ChangeSet changes, StudyEntry entry, bool streakEligible, long? dayMilliseconds = null)
    {
        using SqliteCommand command = changes.Command("""
            INSERT INTO study_session(id, day, elapsed_ms, subject_id, task_id, note, source, streak_eligible, day_elapsed_ms)
            VALUES ($id, $day, $elapsed, $subject, $task, $note, $source, $eligible, $dayElapsed);
            """);
        command.Parameters.AddWithValue("$id", entry.Id);
        command.Parameters.AddWithValue("$day", StoreDay(entry.Day));
        command.Parameters.AddWithValue("$elapsed", entry.ElapsedMilliseconds);
        CategoryParameters(command, entry.SubjectId, entry.TaskId, entry.Note);
        command.Parameters.AddWithValue("$source", (int)entry.Source);
        command.Parameters.AddWithValue("$eligible", streakEligible);
        command.Parameters.AddWithValue("$dayElapsed", (object?)dayMilliseconds ?? DBNull.Value);
        command.ExecuteNonQuery();

        if (entry.TimerSummary is { } summary)
        {
            using SqliteCommand save = changes.Command("""
                INSERT INTO study_timer_summary(session_id, payload) VALUES ($id, $payload)
                ON CONFLICT(session_id) DO UPDATE SET payload = excluded.payload;
                """);
            save.Parameters.AddWithValue("$id", entry.Id);
            save.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(summary, SqliteStore.Json));
            save.ExecuteNonQuery();
        }
    }

    public static long DayMilliseconds(ChangeSet changes, DateOnly day)
    {
        using SqliteCommand command = changes.Command("""
            SELECT COALESCE((SELECT display_ms FROM study_day_totals WHERE day = $day), 0);
            """);
        command.Parameters.AddWithValue("$day", StoreDay(day));
        return (long)command.ExecuteScalar()!;
    }

    public static bool Update(ChangeSet changes, string id, string? subjectId, string? taskId, string note)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;
        using SqliteCommand command = changes.Command("""
            UPDATE study_session SET subject_id = $subject, task_id = $task, note = $note WHERE id = $id;
            """);
        command.Parameters.AddWithValue("$id", id);
        CategoryParameters(command, subjectId, taskId, note);
        return command.ExecuteNonQuery() == 1;
    }

    public static StudyHistoryPage History(ChangeSet changes, int limit, StudyHistoryCursor? before = null,
        StudyHistoryFilter? filter = null)
    {
        const string select = """
            SELECT s.id, s.day, s.elapsed_ms, s.subject_id, s.task_id, s.note, s.source, s.rowid, summary.payload
            FROM study_session s LEFT JOIN study_timer_summary summary ON summary.session_id = s.id
            """;
        using SqliteCommand command = changes.Command(select);
        var conditions = new List<string>();
        if (filter is { } scope)
        {
            ArgumentOutOfRangeException.ThrowIfGreaterThan(scope.Start, scope.End, nameof(filter));
            conditions.Add("s.day BETWEEN $start AND $end");
            command.Parameters.AddWithValue("$start", StoreDay(scope.Start));
            command.Parameters.AddWithValue("$end", StoreDay(scope.End));
            if (scope.MatchSubject)
            {
                conditions.Add("s.subject_id IS $subject");
                command.Parameters.AddWithValue("$subject", (object?)scope.SubjectId ?? DBNull.Value);
            }
        }
        if (before is { } cursor)
        {
            conditions.Add("(s.day, s.rowid) < ($day, $rowid)");
            command.Parameters.AddWithValue("$day", StoreDay(cursor.Day));
            command.Parameters.AddWithValue("$rowid", cursor.RowId);
        }
        if (conditions.Count > 0)
            command.CommandText += " WHERE " + string.Join(" AND ", conditions);
        command.CommandText += " ORDER BY s.day DESC, s.rowid DESC LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", (long)limit + 1);
        using SqliteDataReader rows = command.ExecuteReader();
        var entries = new List<StudyEntry>();
        StudyHistoryCursor next = default;
        while (entries.Count < limit && rows.Read())
        {
            DateOnly day = ReadDay(rows, 1);
            entries.Add(new(rows.GetString(0), day, rows.GetInt64(2), NullableString(rows, 3),
                NullableString(rows, 4), rows.GetString(5), (StudySource)rows.GetInt32(6))
            {
                TimerSummary = rows.IsDBNull(8) ? null : JsonSerializer.Deserialize<StudySessionSummary>(rows.GetString(8), SqliteStore.Json)
            });
            next = new(day, rows.GetInt64(7));
        }
        return new(changes.State.Study!.Revision, entries, rows.Read() ? next : null);
    }

    public static List<DailySubjectTotal> ReadDailyTotals(ChangeSet changes, DateOnly start, DateOnly end)
    {
        using SqliteCommand command = changes.Command("""
            SELECT day, subject_id, SUM(elapsed_ms), SUM(CASE WHEN instr(id, '~') = 0 THEN 1 ELSE 0 END)
            FROM study_session WHERE day BETWEEN $start AND $end GROUP BY day, subject_id;
            """);
        command.Parameters.AddWithValue("$start", StoreDay(start));
        command.Parameters.AddWithValue("$end", StoreDay(end));
        using SqliteDataReader rows = command.ExecuteReader();
        var totals = new List<DailySubjectTotal>();
        while (rows.Read())
            totals.Add(new(ReadDay(rows, 0), NullableString(rows, 1), rows.GetInt64(2), rows.GetInt64(3)));
        return totals;
    }

    public static StudyDayTotal[] CalendarDays(ChangeSet changes, DateOnly today)
    {
        DateOnly start = today.Year > 1 ? today.AddYears(-1).AddDays(1) : DateOnly.MinValue;
        StudyDayTotal[] days = Enumerable.Range(0, today.DayNumber - start.DayNumber + 1)
            .Select(offset => new StudyDayTotal(start.AddDays(offset), 0)).ToArray();

        using SqliteCommand command = changes.Command("""
            SELECT day, SUM(elapsed_ms)
            FROM study_session WHERE day BETWEEN $start AND $today GROUP BY day;
            """);
        command.Parameters.AddWithValue("$start", StoreDay(start));
        command.Parameters.AddWithValue("$today", StoreDay(today));
        using SqliteDataReader rows = command.ExecuteReader();
        while (rows.Read())
        {
            DateOnly day = ReadDay(rows, 0);
            days[day.DayNumber - start.DayNumber] = new(day, rows.GetInt64(1));
        }
        return days;
    }

    public static StudyPeriod Summarize(List<DailySubjectTotal> totals, DateOnly start, DateOnly end)
    {
        long[] days = new long[end.DayNumber - start.DayNumber + 1];
        var subjects = new Dictionary<string, long>(StringComparer.Ordinal);
        long sessions = 0;
        foreach (DailySubjectTotal total in totals)
        {
            if (total.Day < start || total.Day > end)
                continue;
            string subject = total.SubjectId ?? "";
            days[total.Day.DayNumber - start.DayNumber] += total.ElapsedMilliseconds;
            subjects[subject] = subjects.GetValueOrDefault(subject) + total.ElapsedMilliseconds;
            sessions += total.SessionCount;
        }
        long elapsed = days.Sum();
        return new(start, end, elapsed, sessions,
            days.Select((duration, day) => new StudyDayTotal(start.AddDays(day), duration)).ToArray(),
            subjects.OrderByDescending(pair => pair.Value)
                .Select(pair => new StudySubjectTotal(pair.Key.Length > 0 ? pair.Key : null, pair.Value,
                    elapsed > 0 ? (double)pair.Value / elapsed : 0)).ToArray());
    }

    public static Dictionary<string, (long Total, long Today)> TaskTotals(ChangeSet changes, DateOnly today)
    {
        using SqliteCommand command = changes.Command("""
            SELECT task_id, SUM(elapsed_ms), SUM(CASE WHEN day = $today THEN elapsed_ms ELSE 0 END)
            FROM study_task_day WHERE day <= $today GROUP BY task_id;
            """);
        command.Parameters.AddWithValue("$today", StoreDay(today));
        using SqliteDataReader rows = command.ExecuteReader();
        var totals = new Dictionary<string, (long, long)>(StringComparer.Ordinal);
        while (rows.Read())
            totals.Add(rows.GetString(0), (rows.GetInt64(1), rows.GetInt64(2)));
        return totals;
    }

    /// <summary>Timer study, the time that counts toward streaks, from <paramref name="start"/> to <paramref name="end"/>.</summary>
    public static long StreakMilliseconds(ChangeSet changes, DateOnly start, DateOnly end)
    {
        using SqliteCommand command = changes.Command("""
            SELECT COALESCE(SUM(streak_ms), 0) FROM study_day_totals WHERE day >= $start AND day <= $end;
            """);
        command.Parameters.AddWithValue("$start", StoreDay(start));
        command.Parameters.AddWithValue("$end", StoreDay(end));
        return (long)command.ExecuteScalar()!;
    }

    public static (long Today, List<int> QualifiedDays) StreakDays(ChangeSet changes, DateOnly today)
    {
        using SqliteCommand command = changes.Command("""
            SELECT day, streak_ms FROM study_day_totals
            WHERE day <= $today AND (streak_ms >= $target OR day = $today) ORDER BY day;
            """);
        command.Parameters.AddWithValue("$today", StoreDay(today));
        long target = StudyRules.DailyStreakMinutes * Minute;
        command.Parameters.AddWithValue("$target", target);
        using SqliteDataReader rows = command.ExecuteReader();
        var qualifiedDays = new List<int>();
        long todayTime = 0;
        while (rows.Read())
        {
            DateOnly day = ReadDay(rows, 0);
            long duration = rows.GetInt64(1);
            if (day == today)
                todayTime = duration;
            if (duration >= target)
                qualifiedDays.Add(day.DayNumber);
        }
        return (todayTime, qualifiedDays);
    }

    private static void CategoryParameters(SqliteCommand command, string? subjectId, string? taskId, string note)
    {
        command.Parameters.AddWithValue("$subject", (object?)subjectId ?? DBNull.Value);
        command.Parameters.AddWithValue("$task", (object?)taskId ?? DBNull.Value);
        command.Parameters.AddWithValue("$note", note);
    }

    private static DateOnly ReadDay(SqliteDataReader rows, int index) =>
        DateOnly.ParseExact(rows.GetString(index), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string StoreDay(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? NullableString(SqliteDataReader rows, int index) => rows.IsDBNull(index) ? null : rows.GetString(index);
}
