using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.Sqlite;

namespace PitoRealm.Core;

internal sealed class SqliteStore : IDisposable
{
    private readonly FileStream ownerLock;
    private readonly SqliteConnection connection;
    private readonly string fullPath;
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    public SqliteStore(string path)
    {
        fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        try
        {
            ownerLock = new FileStream(fullPath + ".lock", FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException exception)
        {
            throw new IOException($"PitoRealm could not acquire ownership of '{fullPath}'.", exception);
        }

        connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Pooling = false,
            DefaultTimeout = 5
        }.ToString());
        try
        {
            connection.Open();
            using (SqliteCommand settings = connection.CreateCommand())
            {
                settings.CommandText = "PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL;";
                settings.ExecuteNonQuery();
            }
            using SqliteTransaction transaction = connection.BeginTransaction();
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "PRAGMA user_version;";
            long version = (long)command.ExecuteScalar()!;
            if (version is < 0 or > 6)
                throw new InvalidDataException($"Unsupported PitoRealm database schema version {version}.");

            if (version == 0)
            {
                command.CommandText = """
                    CREATE TABLE city_state (
                        id INTEGER PRIMARY KEY CHECK (id = 1),
                        payload TEXT NOT NULL
                    );
                    CREATE TABLE command_receipt (
                        id TEXT PRIMARY KEY,
                        request TEXT NOT NULL,
                        outcome TEXT NOT NULL
                    );
                    CREATE TABLE history (
                        sequence INTEGER PRIMARY KEY,
                        event_type TEXT NOT NULL,
                        at_ms INTEGER NOT NULL,
                        copper INTEGER NOT NULL,
                        silver INTEGER NOT NULL,
                        gold INTEGER NOT NULL,
                        payload TEXT NOT NULL
                    );
                    """;
                command.ExecuteNonQuery();
            }
            if (version < 2)
            {
                command.CommandText = """
                    CREATE TABLE study_session (
                        id TEXT PRIMARY KEY,
                        day TEXT NOT NULL,
                        elapsed_ms INTEGER NOT NULL,
                        subject_id TEXT,
                        task_id TEXT,
                        note TEXT NOT NULL,
                        source INTEGER NOT NULL,
                        streak_eligible INTEGER NOT NULL
                    );
                    CREATE INDEX study_session_day ON study_session(day);
                    CREATE INDEX study_session_task ON study_session(task_id) WHERE task_id IS NOT NULL;
                    """;
                command.ExecuteNonQuery();
            }
            if (version < 3)
            {
                command.CommandText = """
                    ALTER TABLE study_session ADD COLUMN day_elapsed_ms INTEGER;
                    """;
                command.ExecuteNonQuery();
            }
            if (version < 4)
            {
                command.CommandText = """
                    CREATE TABLE IF NOT EXISTS focus_checkpoint (
                        id INTEGER PRIMARY KEY CHECK (id = 1),
                        session_id TEXT NOT NULL,
                        elapsed_ticks INTEGER NOT NULL,
                        paused_at_ticks INTEGER,
                        paused_ticks INTEGER NOT NULL,
                        simulated_utc_ticks INTEGER NOT NULL
                    );
                    PRAGMA user_version = 4;
                    """;
                command.ExecuteNonQuery();
            }
            if (version < 5)
            {
                command.CommandText = """
                    CREATE TABLE IF NOT EXISTS study_day_totals (
                        day TEXT PRIMARY KEY,
                        display_ms INTEGER NOT NULL,
                        streak_ms INTEGER NOT NULL
                    ) WITHOUT ROWID;
                    CREATE TABLE IF NOT EXISTS study_task_day (
                        task_id TEXT NOT NULL,
                        day TEXT NOT NULL,
                        elapsed_ms INTEGER NOT NULL,
                        PRIMARY KEY (task_id, day)
                    ) WITHOUT ROWID;
                    DELETE FROM study_day_totals;
                    INSERT INTO study_day_totals
                    SELECT day, SUM(COALESCE(day_elapsed_ms, elapsed_ms)),
                        SUM(CASE WHEN streak_eligible = 1 THEN elapsed_ms ELSE 0 END)
                    FROM study_session GROUP BY day;
                    DELETE FROM study_task_day;
                    INSERT INTO study_task_day
                    SELECT task_id, day, SUM(elapsed_ms)
                    FROM study_session WHERE task_id IS NOT NULL GROUP BY task_id, day;

                    CREATE TRIGGER IF NOT EXISTS study_totals_after_insert AFTER INSERT ON study_session
                    BEGIN
                        INSERT INTO study_day_totals VALUES (
                            NEW.day, COALESCE(NEW.day_elapsed_ms, NEW.elapsed_ms),
                            CASE WHEN NEW.streak_eligible = 1 THEN NEW.elapsed_ms ELSE 0 END)
                        ON CONFLICT(day) DO UPDATE SET display_ms = display_ms + excluded.display_ms,
                            streak_ms = streak_ms + excluded.streak_ms;
                        INSERT INTO study_task_day
                        SELECT NEW.task_id, NEW.day, NEW.elapsed_ms WHERE NEW.task_id IS NOT NULL
                        ON CONFLICT(task_id, day) DO UPDATE SET elapsed_ms = elapsed_ms + excluded.elapsed_ms;
                    END;

                    CREATE TRIGGER IF NOT EXISTS study_totals_after_reassign AFTER UPDATE OF task_id ON study_session
                    WHEN NEW.task_id IS NOT OLD.task_id
                    BEGIN
                        UPDATE study_task_day SET elapsed_ms = elapsed_ms - OLD.elapsed_ms
                            WHERE task_id = OLD.task_id AND day = OLD.day;
                        DELETE FROM study_task_day WHERE task_id = OLD.task_id AND day = OLD.day AND elapsed_ms = 0;
                        INSERT INTO study_task_day
                        SELECT NEW.task_id, NEW.day, NEW.elapsed_ms WHERE NEW.task_id IS NOT NULL
                        ON CONFLICT(task_id, day) DO UPDATE SET elapsed_ms = elapsed_ms + excluded.elapsed_ms;
                    END;
                    PRAGMA user_version = 5;
                    """;
                command.ExecuteNonQuery();
            }
            if (version < 6)
            {
                // Manual logs only track progress: they never count toward the streak or its rewards.
                // Coins already paid stay paid.
                command.CommandText = """
                    UPDATE study_session SET streak_eligible = 0 WHERE source = 1 AND streak_eligible = 1;
                    UPDATE study_day_totals SET streak_ms = COALESCE((
                        SELECT SUM(elapsed_ms) FROM study_session
                        WHERE study_session.day = study_day_totals.day AND streak_eligible = 1), 0);
                    PRAGMA user_version = 6;
                    """;
                command.ExecuteNonQuery();
            }
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS study_timer_summary (
                    session_id TEXT PRIMARY KEY REFERENCES study_session(id) ON DELETE CASCADE,
                    payload TEXT NOT NULL
                );
                """;
            command.ExecuteNonQuery();
            transaction.Commit();
        }
        catch
        {
            connection.Dispose();
            ownerLock.Dispose();
            throw;
        }
    }

    public void ArchiveClassic()
    {
        using SqliteCommand read = connection.CreateCommand();
        read.CommandText = "SELECT payload FROM city_state WHERE id = 1";
        if (read.ExecuteScalar() is not string payload ||
            JsonSerializer.Deserialize<GameState>(payload, Json)?.RulesVersion != Rules.Version)
            return;
        string archive = fullPath + ".classic";
        if (File.Exists(archive))
            return;
        string temporary = archive + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var backup = new SqliteConnection(new SqliteConnectionStringBuilder
                   { DataSource = temporary, Pooling = false }.ToString()))
            {
                backup.Open();
                connection.BackupDatabase(backup);
                using SqliteCommand mode = backup.CreateCommand();
                mode.CommandText = "PRAGMA journal_mode=DELETE;";
                mode.ExecuteNonQuery();
            }
            File.Move(temporary, archive);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    public T Transaction<T>(Func<ChangeSet, T> operation, Func<GameState>? create = null)
    {
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand read = connection.CreateCommand();
        read.Transaction = transaction;
        read.CommandText = """
            SELECT payload, session_id, elapsed_ticks, paused_at_ticks, paused_ticks, simulated_utc_ticks
            FROM city_state LEFT JOIN focus_checkpoint USING (id) WHERE city_state.id = 1;
            """;
        GameState state;
        bool initialized;
        bool checkpoint = false;
        using (SqliteDataReader row = read.ExecuteReader())
        {
            initialized = row.Read();
            state = initialized ? JsonSerializer.Deserialize<GameState>(row.GetString(0), Json)! :
                create?.Invoke() ?? throw new InvalidDataException("City state was not initialized.");
            checkpoint = initialized && !row.IsDBNull(1);
            if (checkpoint && state.Focus is { } focus && row.GetString(1) == focus.Id)
            {
                focus.ElapsedTicks = row.GetInt64(2);
                focus.GuardPausedAt = row.IsDBNull(3) ? null : row.GetInt64(3);
                focus.GuardPausedTicks = row.GetInt64(4);
                state.SimulatedUntil = new DateTimeOffset(row.GetInt64(5), TimeSpan.Zero);
            }
        }
        bool supported = state.World is null ? state.RulesVersion == Rules.Version
            : state.RulesVersion is >= WorldRules.PopulationlessVersion and <= WorldRules.Version;
        if (!supported)
            throw new InvalidDataException($"Unsupported PitoRealm rules version {state.RulesVersion}.");

        var changes = new ChangeSet(connection, transaction, state);
        T result = operation(changes);
        if (changes.Dirty || !initialized)
        {
            using SqliteCommand save = connection.CreateCommand();
            save.Transaction = transaction;
            save.CommandText = """
                INSERT INTO city_state(id, payload) VALUES (1, $payload)
                ON CONFLICT(id) DO UPDATE SET payload = excluded.payload;
                """;
            save.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(state, Json));
            save.ExecuteNonQuery();
            if (checkpoint)
            {
                save.CommandText = "DELETE FROM focus_checkpoint WHERE id = 1";
                save.Parameters.Clear();
                save.ExecuteNonQuery();
            }
        }
        else if (changes.FocusDirty && state.Focus is { } focus)
        {
            using SqliteCommand save = changes.Command("""
                INSERT INTO focus_checkpoint (id, session_id, elapsed_ticks, paused_at_ticks, paused_ticks, simulated_utc_ticks)
                VALUES (1, $session, $elapsed, $pausedAt, $paused, $simulated)
                ON CONFLICT(id) DO UPDATE SET session_id = excluded.session_id, elapsed_ticks = excluded.elapsed_ticks,
                    paused_at_ticks = excluded.paused_at_ticks, paused_ticks = excluded.paused_ticks,
                    simulated_utc_ticks = excluded.simulated_utc_ticks;
                """);
            save.Parameters.AddWithValue("$session", focus.Id);
            save.Parameters.AddWithValue("$elapsed", focus.ElapsedTicks);
            save.Parameters.AddWithValue("$pausedAt", (object?)focus.GuardPausedAt ?? DBNull.Value);
            save.Parameters.AddWithValue("$paused", focus.GuardPausedTicks);
            save.Parameters.AddWithValue("$simulated", state.SimulatedUntil.UtcTicks);
            save.ExecuteNonQuery();
        }
        transaction.Commit();
        return result;
    }

    public IReadOnlyList<HistoryEntry> ReadHistory(long? before, int limit)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT sequence, event_type, at_ms, copper, silver, gold, payload
            FROM history WHERE ($before IS NULL OR sequence < $before)
            ORDER BY sequence DESC LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$before", before is null ? DBNull.Value : before.Value);
        command.Parameters.AddWithValue("$limit", limit);
        using SqliteDataReader rows = command.ExecuteReader();
        var entries = new List<HistoryEntry>();
        while (rows.Read())
        {
            entries.Add(new(rows.GetInt64(0), rows.GetString(1), DateTimeOffset.FromUnixTimeMilliseconds(rows.GetInt64(2)),
                new(rows.GetInt64(3), rows.GetInt64(4), rows.GetInt64(5)),
                JsonSerializer.Deserialize<JsonElement>(rows.GetString(6), Json)));
        }
        return entries;
    }

    /// <summary>Writes a consistent, compacted copy of the save. The destination must not exist yet.</summary>
    public void BackupTo(string destination)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "VACUUM INTO $destination;";
        command.Parameters.AddWithValue("$destination", destination);
        command.ExecuteNonQuery();
    }

    public void Dispose()
    {
        connection.Dispose();
        ownerLock.Dispose();
    }
}

internal sealed class ChangeSet(SqliteConnection connection, SqliteTransaction transaction, GameState state)
{
    public GameState State { get; } = state;
    public bool Dirty { get; set; }
    public DateTimeOffset? ActiveFoodUntil { get; set; }
    public DateTimeOffset? ActiveFoodFrom { get; set; }
    public bool FocusDirty { get; set; }

    public void Record(string type, DateTimeOffset at, object data, Coins delta = default)
    {
        Coins balance = State.Wallet + delta;
        if (!balance.Covers(default))
            throw new InvalidOperationException("A transaction would leave a negative balance.");

        State.Wallet = balance;
        State.HistoryVersion = checked(State.HistoryVersion + 1);
        Dirty = true;
        using SqliteCommand command = Command("""
            INSERT INTO history(sequence, event_type, at_ms, copper, silver, gold, payload)
            VALUES ($seq, $type, $at, $c, $s, $g, $payload);
            """);
        command.Parameters.AddWithValue("$seq", State.HistoryVersion);
        command.Parameters.AddWithValue("$type", type);
        command.Parameters.AddWithValue("$at", at.ToUnixTimeMilliseconds());
        command.Parameters.AddWithValue("$c", delta.Copper);
        command.Parameters.AddWithValue("$s", delta.Silver);
        command.Parameters.AddWithValue("$g", delta.Gold);
        command.Parameters.AddWithValue("$payload", JsonSerializer.Serialize(data, SqliteStore.Json));
        command.ExecuteNonQuery();
    }

    public CommandResult? Receipt(string id, string request)
    {
        using SqliteCommand command = Command("SELECT request, outcome FROM command_receipt WHERE id = $id");
        command.Parameters.AddWithValue("$id", id);
        using SqliteDataReader row = command.ExecuteReader();
        if (!row.Read())
            return null;

        return row.GetString(0) == request
            ? JsonSerializer.Deserialize<CommandResult>(row.GetString(1), SqliteStore.Json)
            : CommandResult.Error("operation_conflict");
    }

    public void SaveReceipt(string id, string request, CommandResult result)
    {
        using SqliteCommand command = Command("""
            INSERT INTO command_receipt(id, request, outcome) VALUES ($id, $request, $outcome);
            """);
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$request", request);
        command.Parameters.AddWithValue("$outcome", JsonSerializer.Serialize(result, SqliteStore.Json));
        command.ExecuteNonQuery();
    }

    internal SqliteCommand Command(string sql)
    {
        SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return command;
    }
}
