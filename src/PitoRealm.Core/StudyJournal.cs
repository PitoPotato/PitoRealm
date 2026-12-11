using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace PitoRealm.Core;

internal static class StudyJournal
{
    private const long Minute = 60_000;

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
                entries.Add(new(focus.Id, StudyRules.LocalDay(at), focus.ElapsedMilliseconds, null, null, "", StudySource.Imported));
            }
        }
        foreach (StudyEntry entry in entries)
            Insert(changes, entry, streakEligible: false);
    }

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
    }

    public static long DayMilliseconds(ChangeSet changes, DateOnly day)
    {
        using SqliteCommand command = changes.Command("""
            SELECT COALESCE(SUM(COALESCE(day_elapsed_ms, elapsed_ms)), 0)
            FROM study_session WHERE day = $day;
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

    public static StudyHistoryPage History(ChangeSet changes, int limit, StudyHistoryCursor? before = null)
    {
        const string select = "SELECT id, day, elapsed_ms, subject_id, task_id, note, source, rowid FROM study_session ";
        const string order = "ORDER BY day DESC, rowid DESC LIMIT $limit;";
        using SqliteCommand command = changes.Command(before is null ? select + order :
            select + "WHERE (day, rowid) < ($day, $rowid) " + order);
        if (before is { } cursor)
        {
            command.Parameters.AddWithValue("$day", StoreDay(cursor.Day));
            command.Parameters.AddWithValue("$rowid", cursor.RowId);
        }
        command.Parameters.AddWithValue("$limit", (long)limit + 1);
        using SqliteDataReader rows = command.ExecuteReader();
        var entries = new List<StudyEntry>();
        StudyHistoryCursor next = default;
        while (entries.Count < limit && rows.Read())
        {
            DateOnly day = ReadDay(rows, 1);
            entries.Add(new(rows.GetString(0), day, rows.GetInt64(2), NullableString(rows, 3),
                NullableString(rows, 4), rows.GetString(5), (StudySource)rows.GetInt32(6)));
            next = new(day, rows.GetInt64(7));
        }
        return new(changes.State.Study!.Revision, entries, rows.Read() ? next : null);
    }

    public static (long Minutes, StudyDay[] Days, StudySubjectTime[] Subjects) WeekTotals(
        ChangeSet changes, DateOnly monday, DateOnly today)
    {
        using SqliteCommand command = changes.Command("""
            SELECT day, subject_id, SUM(elapsed_ms)
            FROM study_session WHERE day BETWEEN $monday AND $today GROUP BY day, subject_id;
            """);
        command.Parameters.AddWithValue("$monday", StoreDay(monday));
        command.Parameters.AddWithValue("$today", StoreDay(today));
        using SqliteDataReader rows = command.ExecuteReader();
        long[] days = new long[7];
        var subjects = new Dictionary<string, long>(StringComparer.Ordinal);
        while (rows.Read())
        {
            long duration = rows.GetInt64(2);
            string subject = NullableString(rows, 1) ?? "";
            days[ReadDay(rows, 0).DayNumber - monday.DayNumber] += duration;
            subjects[subject] = subjects.GetValueOrDefault(subject) + duration;
        }
        return (days.Sum() / Minute,
            days.Select((duration, day) => new StudyDay(monday.AddDays(day), duration / Minute)).ToArray(),
            subjects.OrderByDescending(pair => pair.Value)
                .Select(pair => new StudySubjectTime(pair.Key.Length > 0 ? pair.Key : null, pair.Value / Minute)).ToArray());
    }

    public static Dictionary<string, (long Total, long Today)> TaskTotals(ChangeSet changes, DateOnly today)
    {
        using SqliteCommand command = changes.Command("""
            SELECT task_id, SUM(elapsed_ms), SUM(CASE WHEN day = $today THEN elapsed_ms ELSE 0 END)
            FROM study_session WHERE task_id IS NOT NULL AND day <= $today GROUP BY task_id;
            """);
        command.Parameters.AddWithValue("$today", StoreDay(today));
        using SqliteDataReader rows = command.ExecuteReader();
        var totals = new Dictionary<string, (long, long)>(StringComparer.Ordinal);
        while (rows.Read())
            totals.Add(rows.GetString(0), (rows.GetInt64(1), rows.GetInt64(2)));
        return totals;
    }

    public static (long Today, List<int> QualifiedDays) StreakDays(ChangeSet changes, DateOnly today)
    {
        using SqliteCommand command = changes.Command("""
            SELECT day, SUM(elapsed_ms) FROM study_session
            WHERE streak_eligible = 1 AND day <= $today GROUP BY day
            HAVING SUM(elapsed_ms) >= $target OR day = $today ORDER BY day;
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
