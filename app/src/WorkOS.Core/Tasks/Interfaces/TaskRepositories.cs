using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Tasks.Interfaces;

public interface ITaskRepository : IRepository<TaskItem>
{
    Task<List<TaskItem>> GetOpenAsync(Guid? projectId = null);
    Task<List<TaskItem>> GetByProjectAsync(Guid projectId);      // includes done, for the graph
    Task<List<TaskItem>> GetDueBetweenAsync(DateTime fromUtc, DateTime toUtc);
}

public interface ITaskLinkRepository : IRepository<TaskLink>
{
    Task<List<TaskLink>> GetForTasksAsync(IEnumerable<Guid> taskIds);
    Task<List<TaskLink>> GetAllActiveAsync();
}

public interface ITaskEventRepository
{
    Task AddAsync(TaskEvent e);                                  // append-only: no update
    Task AddRangeAsync(IEnumerable<TaskEvent> events);
    Task<List<TaskEvent>> GetForTaskAsync(Guid taskId);
    Task<List<TaskEvent>> GetCausedByAsync(Guid taskId);
}
