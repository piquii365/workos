using WorkOS.Core.Shared.Dal;
using WorkOS.Core.Tasks.Interfaces;

namespace WorkOS.Core.Tasks.Dal;

public class TaskRepository(AppDatabase db) : Repository<TaskItem>(db), ITaskRepository
{
    public async Task<List<TaskItem>> GetOpenAsync(Guid? projectId = null)
    {
        var q = (await Db).Table<TaskItem>()
            .Where(t => t.DeletedAt == null && t.Status != TaskStatus.Done && t.Status != TaskStatus.Dropped);
        if (projectId is { } p) q = q.Where(t => t.ProjectId == p);
        // Tasks with a due date first, soonest first; undated ones after
        return Utc(await q.ToListAsync()).OrderBy(t => t.DueAt is null).ThenBy(t => t.DueAt).ToList();
    }

    public async Task<List<TaskItem>> GetByProjectAsync(Guid projectId) =>
        Utc(await (await Db).Table<TaskItem>().Where(t => t.DeletedAt == null && t.ProjectId == projectId).ToListAsync());

    public async Task<List<TaskItem>> GetDueBetweenAsync(DateTime fromUtc, DateTime toUtc) =>
        Utc(await (await Db).Table<TaskItem>()
            .Where(t => t.DeletedAt == null && t.DueAt >= fromUtc && t.DueAt < toUtc).ToListAsync());
}

public class TaskLinkRepository(AppDatabase db) : Repository<TaskLink>(db), ITaskLinkRepository
{
    public async Task<List<TaskLink>> GetForTasksAsync(IEnumerable<Guid> taskIds)
    {
        var ids = taskIds.ToHashSet();
        return (await GetAllAsync()).Where(l => ids.Contains(l.FromTaskId) || ids.Contains(l.ToTaskId)).ToList();
    }

    public Task<List<TaskLink>> GetAllActiveAsync() => GetAllAsync();
}

/// <summary>Events are append-only, and they sync through the outbox like everything else.</summary>
public class TaskEventRepository(AppDatabase database) : ITaskEventRepository
{
    private readonly Repository<TaskEvent> _inner = new(database);

    public Task AddAsync(TaskEvent e) => _inner.SaveAsync(e);

    public async Task AddRangeAsync(IEnumerable<TaskEvent> events)
    {
        var list = events.ToList();
        if (list.Count == 0) return;
        var db = await database.GetAsync();
        await db.RunInTransactionAsync(conn =>
        {
            foreach (var e in list)
            {
                conn.Insert(e);
                Repository<TaskEvent>.Enqueue(conn, nameof(TaskEvent), e.Id, e.UpdatedAt);
            }
        });
    }

    public async Task<List<TaskEvent>> GetForTaskAsync(Guid taskId) =>
        Fix(await (await database.GetAsync()).Table<TaskEvent>().Where(e => e.TaskId == taskId).OrderBy(e => e.At).ToListAsync());

    public async Task<List<TaskEvent>> GetCausedByAsync(Guid taskId) =>
        Fix(await (await database.GetAsync()).Table<TaskEvent>().Where(e => e.CausedByTaskId == taskId).ToListAsync());

    private static List<TaskEvent> Fix(List<TaskEvent> rows)
    {
        foreach (var r in rows) UtcKinds.Apply(r);
        return rows;
    }
}
