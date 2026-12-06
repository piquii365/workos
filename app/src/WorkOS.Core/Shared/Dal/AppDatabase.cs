using SQLite;

namespace WorkOS.Core.Shared.Dal;

/// <summary>Where the database file lives. Implemented in the App (FileSystem.AppDataDirectory) and in tests.</summary>
public interface IAppPaths
{
    string DataDirectory { get; }
}

/// <summary>
/// The device database. sqlite-net maps plain classes without attributes: CreateFlags.ImplicitPK makes a
/// property called Id the primary key, and get-only properties (IsDone, IsDeleted) are never stored.
/// </summary>
public sealed class AppDatabase(IAppPaths paths) : IAsyncDisposable
{
    public const int SchemaVersion = 1;
    private SQLiteAsyncConnection? _db;
    private readonly SemaphoreSlim _lock = new(1, 1);

    internal static readonly Type[] Tables =
    [
        typeof(Space), typeof(Project), typeof(TaskItem), typeof(TaskLink), typeof(TaskEvent),
        typeof(Commitment), typeof(Capture), typeof(Note), typeof(NoteItem), typeof(TimeEntry),
        typeof(OutboxEntry), typeof(SyncStateRow)
    ];

    public string FilePath => Path.Combine(paths.DataDirectory, "workos.db3");

    public async Task<SQLiteAsyncConnection> GetAsync()
    {
        if (_db is not null) return _db;
        await _lock.WaitAsync();
        try
        {
            if (_db is not null) return _db;
            Directory.CreateDirectory(paths.DataDirectory);
            // Ticks keep full precision. sqlite-net reads them back as Unspecified; Repository marks them UTC.
            var db = new SQLiteAsyncConnection(new SQLiteConnectionString(FilePath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.FullMutex,
                storeDateTimeAsTicks: true));

            await db.ExecuteScalarAsync<string>("PRAGMA journal_mode = WAL;");
            foreach (var t in Tables)
                await db.CreateTableAsync(t, CreateFlags.ImplicitPK);

            await CreateIndexesAsync(db);
            await MigrateAsync(db);
            return _db = db;
        }
        finally { _lock.Release(); }
    }

    // Indexes live here, not as attributes on entities
    private static async Task CreateIndexesAsync(SQLiteAsyncConnection db)
    {
        string[] sql =
        [
            "CREATE INDEX IF NOT EXISTS ix_task_project ON TaskItem(ProjectId)",
            "CREATE INDEX IF NOT EXISTS ix_task_status ON TaskItem(Status)",
            "CREATE INDEX IF NOT EXISTS ix_task_due ON TaskItem(DueAt)",
            "CREATE INDEX IF NOT EXISTS ix_link_from ON TaskLink(FromTaskId)",
            "CREATE INDEX IF NOT EXISTS ix_link_to ON TaskLink(ToTaskId)",
            "CREATE INDEX IF NOT EXISTS ix_event_task ON TaskEvent(TaskId)",
            "CREATE INDEX IF NOT EXISTS ix_event_cause ON TaskEvent(CausedByTaskId)",
            "CREATE INDEX IF NOT EXISTS ix_noteitem_note ON NoteItem(NoteId)",
            "CREATE INDEX IF NOT EXISTS ix_noteitem_followup ON NoteItem(Status, FollowUpAt)",
            "CREATE UNIQUE INDEX IF NOT EXISTS ux_outbox ON OutboxEntry(EntityType, EntityId)",
            "CREATE UNIQUE INDEX IF NOT EXISTS ux_syncstate ON SyncStateRow(Key)"
        ];
        foreach (var s in sql) await db.ExecuteAsync(s);
    }

    private static async Task MigrateAsync(SQLiteAsyncConnection db)
    {
        var v = await db.ExecuteScalarAsync<int>("PRAGMA user_version;");
        // if (v < 2) { ... }   one block per schema version; bump SchemaVersion with it
        if (v < SchemaVersion) await db.ExecuteAsync($"PRAGMA user_version = {SchemaVersion};");
    }

    public async ValueTask DisposeAsync()
    {
        if (_db is not null) await _db.CloseAsync();
        _lock.Dispose();
    }
}

/// <summary>One row per entity changed since the last push. Ten edits to one task leave one row.</summary>
public class OutboxEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EntityType { get; set; } = "";     // "TaskItem"
    public Guid EntityId { get; set; }
    public DateTime ChangedAt { get; set; }
}

public class SyncStateRow
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = "";
    public long Value { get; set; }
}
