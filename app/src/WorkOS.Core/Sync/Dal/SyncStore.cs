using SQLite;
using WorkOS.Core.Inbox.Dto;
using WorkOS.Core.Notes.Dto;
using WorkOS.Core.Projects.Dto;
using WorkOS.Core.Promises.Dto;
using WorkOS.Core.Shared.Dal;
using WorkOS.Core.Sync.Dto;
using WorkOS.Core.Sync.Interfaces;
using WorkOS.Core.Tasks.Dto;
using WorkOS.Core.Time.Dto;

namespace WorkOS.Core.Sync.Dal;

/// <summary>Sync bookkeeping over the outbox table.</summary>
public class SyncStore(AppDatabase database) : ISyncStore
{
    private const string CursorKey = "pull_cursor";

    public async Task<SyncBatchDto> CollectPendingAsync()
    {
        var db = await database.GetAsync();
        var pending = await db.Table<OutboxEntry>().ToListAsync();
        var ids = pending.ToLookup(p => p.EntityType, p => p.EntityId);

        async Task<List<T>> Load<T>() where T : Entity, new()
        {
            var wanted = ids[typeof(T).Name].ToList();
            var rows = new List<T>(wanted.Count);
            foreach (var id in wanted)
                if (await db.FindAsync<T>(id) is { } row) { UtcKinds.Apply(row); rows.Add(row); }
            return rows;
        }

        return new SyncBatchDto
        {
            Spaces = (await Load<Space>()).Select(x => x.ToDto()).ToList(),
            Projects = (await Load<Project>()).Select(x => x.ToDto()).ToList(),
            Tasks = (await Load<TaskItem>()).Select(x => x.ToDto()).ToList(),
            TaskLinks = (await Load<TaskLink>()).Select(x => x.ToDto()).ToList(),
            TaskEvents = (await Load<TaskEvent>()).Select(x => x.ToDto()).ToList(),
            Commitments = (await Load<Commitment>()).Select(x => x.ToDto()).ToList(),
            Captures = (await Load<Capture>()).Select(x => x.ToDto()).ToList(),
            Notes = (await Load<Note>()).Select(x => x.ToDto()).ToList(),
            NoteItems = (await Load<NoteItem>()).Select(x => x.ToDto()).ToList(),
            TimeEntries = (await Load<TimeEntry>()).Select(x => x.ToDto()).ToList(),
        };
    }

    /// <summary>Clears only what was pushed and hasn't been edited again since.</summary>
    public async Task MarkPushedAsync(SyncBatchDto pushed)
    {
        var db = await database.GetAsync();
        var done = new List<(string Type, Guid Id, DateTime Version)>();
        done.AddRange(pushed.Spaces.Select(x => (nameof(Space), x.Id, x.UpdatedAt)));
        done.AddRange(pushed.Projects.Select(x => (nameof(Project), x.Id, x.UpdatedAt)));
        done.AddRange(pushed.Tasks.Select(x => (nameof(TaskItem), x.Id, x.UpdatedAt)));
        done.AddRange(pushed.TaskLinks.Select(x => (nameof(TaskLink), x.Id, x.UpdatedAt)));
        done.AddRange(pushed.TaskEvents.Select(x => (nameof(TaskEvent), x.Id, x.UpdatedAt)));
        done.AddRange(pushed.Commitments.Select(x => (nameof(Commitment), x.Id, x.UpdatedAt)));
        done.AddRange(pushed.Captures.Select(x => (nameof(Capture), x.Id, x.UpdatedAt)));
        done.AddRange(pushed.Notes.Select(x => (nameof(Note), x.Id, x.UpdatedAt)));
        done.AddRange(pushed.NoteItems.Select(x => (nameof(NoteItem), x.Id, x.UpdatedAt)));
        done.AddRange(pushed.TimeEntries.Select(x => (nameof(TimeEntry), x.Id, x.UpdatedAt)));

        await db.RunInTransactionAsync(conn =>
        {
            foreach (var (type, id, version) in done)
                conn.Execute("DELETE FROM OutboxEntry WHERE EntityType = ? AND EntityId = ? AND ChangedAt <= ?",
                             type, id, version);
        });
    }

    /// <summary>
    /// Writes server rows locally without outbox entries, so they're never pushed back.
    /// A row with a pending local edit that is newer than the server's copy is left alone.
    /// </summary>
    public async Task ApplyServerChangesAsync(SyncPullResponseDto pulled)
    {
        var db = await database.GetAsync();
        var pending = (await db.Table<OutboxEntry>().ToListAsync())
            .ToDictionary(p => (p.EntityType, p.EntityId), p => p.ChangedAt);

        await db.RunInTransactionAsync(conn =>
        {
            Apply<Space, SpaceDto>(conn, pending, pulled.Spaces, d => d.Id, d => d.UpdatedAt, (d, _) => d.ToEntity());
            Apply<Project, ProjectDto>(conn, pending, pulled.Projects, d => d.Id, d => d.UpdatedAt, (d, _) => d.ToEntity());
            Apply<TaskItem, TaskDto>(conn, pending, pulled.Tasks, d => d.Id, d => d.UpdatedAt, (d, _) => d.ToEntity());
            Apply<TaskLink, TaskLinkDto>(conn, pending, pulled.TaskLinks, d => d.Id, d => d.UpdatedAt, (d, _) => d.ToEntity());
            Apply<TaskEvent, TaskEventDto>(conn, pending, pulled.TaskEvents, d => d.Id, d => d.UpdatedAt, (d, _) => d.ToEntity());
            Apply<Commitment, CommitmentDto>(conn, pending, pulled.Commitments, d => d.Id, d => d.UpdatedAt, (d, _) => d.ToEntity());
            Apply<Capture, CaptureDto>(conn, pending, pulled.Captures, d => d.Id, d => d.UpdatedAt, (d, local) => d.ApplyTo(local));
            Apply<Note, NoteDto>(conn, pending, pulled.Notes, d => d.Id, d => d.UpdatedAt, (d, _) => d.ToEntity());
            Apply<NoteItem, NoteItemDto>(conn, pending, pulled.NoteItems, d => d.Id, d => d.UpdatedAt, (d, _) => d.ToEntity());
            Apply<TimeEntry, TimeEntryDto>(conn, pending, pulled.TimeEntries, d => d.Id, d => d.UpdatedAt, (d, _) => d.ToEntity());

            conn.Execute("INSERT INTO SyncStateRow (Id, Key, Value) VALUES (?, ?, ?) " +
                         "ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value",
                         Guid.NewGuid(), CursorKey, pulled.Cursor);
        });
    }

    private static void Apply<T, TDto>(SQLiteConnection conn, Dictionary<(string, Guid), DateTime> pending,
        List<TDto> rows, Func<TDto, Guid> id, Func<TDto, DateTime> updatedAt, Func<TDto, T?, T> toEntity)
        where T : Entity, new()
    {
        var type = typeof(T).Name;
        foreach (var dto in rows)
        {
            var local = conn.Find<T>(id(dto));
            if (pending.TryGetValue((type, id(dto)), out var localChange))
            {
                if (localChange > updatedAt(dto)) continue;          // our newer edit wins; it goes up next push
                conn.Execute("DELETE FROM OutboxEntry WHERE EntityType = ? AND EntityId = ?", type, id(dto));
            }
            conn.InsertOrReplace(toEntity(dto, local));
        }
    }

    public async Task<long?> GetCursorAsync()
    {
        var row = await (await database.GetAsync()).Table<SyncStateRow>().Where(r => r.Key == CursorKey).FirstOrDefaultAsync();
        return row?.Value;
    }

    public async Task ResetAsync() =>
        await (await database.GetAsync()).ExecuteAsync("DELETE FROM SyncStateRow WHERE Key = ?", CursorKey);
}
