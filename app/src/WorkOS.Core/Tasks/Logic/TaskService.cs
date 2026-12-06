using System.Globalization;
using WorkOS.Core.Reminders.Logic;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Tasks.Interfaces;

namespace WorkOS.Core.Tasks.Logic;

public record LinkResult(bool Success, TaskLink? Link, List<Guid> LoopPath)
{
    public static LinkResult Ok(TaskLink l) => new(true, l, []);
    public static LinkResult WouldLoop(List<Guid> path) => new(false, null, path);
}

/// <summary>Every task change goes through here, so history, impact and reminders are never skipped.</summary>
public class TaskService(
    ITaskRepository tasks,
    ITaskLinkRepository links,
    ITaskEventRepository events,
    ImpactRecorder impact,
    ReminderPlanner reminders,
    CapacityGuard capacity,
    IClock clock)
{
    public Task<List<TaskItem>> GetOpenAsync(Guid? projectId = null) => tasks.GetOpenAsync(projectId);
    public Task<TaskItem?> GetAsync(Guid id) => tasks.GetAsync(id);
    public Task<List<TaskEvent>> GetHistoryAsync(Guid id) => events.GetForTaskAsync(id);

    public async Task<TaskItem> CreateAsync(string title, Guid? projectId = null, DateTime? due = null,
                                            int? effortMinutes = null, Guid? sourceNoteItemId = null)
    {
        var now = clock.UtcNow;
        var task = TaskItem.Create(title, now, projectId);
        task.DueAt = due;
        task.SetEffort(effortMinutes, now);
        task.SourceNoteItemId = sourceNoteItemId;

        await tasks.SaveAsync(task);
        await events.AddAsync(TaskEvent.Record(task.Id, TaskEventKind.Created, now));
        await reminders.PlanForTaskAsync(task);
        return task;
    }

    public async Task StartAsync(Guid id)
    {
        var task = await Require(id);
        task.Start(clock.UtcNow);
        await tasks.SaveAsync(task);
        await events.AddAsync(TaskEvent.Record(task.Id, TaskEventKind.Started, clock.UtcNow));
    }

    public async Task CompleteAsync(Guid id)
    {
        var task = await Require(id);
        if (task.Status == TaskStatus.Done) return;
        await impact.TrackAsync(task.Id, "Completed", async () =>
        {
            task.Complete(clock.UtcNow);
            await tasks.SaveAsync(task);
        });
        await events.AddAsync(TaskEvent.Record(task.Id, TaskEventKind.Completed, clock.UtcNow));
        reminders.CancelForTask(task.Id);
    }

    public async Task ReopenAsync(Guid id)
    {
        var task = await Require(id);
        await impact.TrackAsync(task.Id, "Reopened", async () =>
        {
            task.Reopen(clock.UtcNow);
            await tasks.SaveAsync(task);
        });
        await events.AddAsync(TaskEvent.Record(task.Id, TaskEventKind.Reopened, clock.UtcNow));
        await reminders.PlanForTaskAsync(task);
    }

    public async Task DropAsync(Guid id, string? reason = null)
    {
        var task = await Require(id);
        await impact.TrackAsync(task.Id, reason ?? "Dropped", async () =>
        {
            task.Drop(clock.UtcNow);
            await tasks.SaveAsync(task);
        });
        await events.AddAsync(TaskEvent.Record(task.Id, TaskEventKind.Dropped, clock.UtcNow, reason: reason));
        reminders.CancelForTask(task.Id);
    }

    /// <summary>The reason is optional here, but the app always asks for it.</summary>
    public async Task RescheduleAsync(Guid id, DateTime? newDue, string? reason)
    {
        var task = await Require(id);
        DateTime? old = null;

        await impact.TrackAsync(task.Id, reason, async () =>
        {
            old = task.Reschedule(newDue, clock.UtcNow);
            await tasks.SaveAsync(task);
        });

        await events.AddAsync(TaskEvent.Record(task.Id, TaskEventKind.DueChanged, clock.UtcNow,
            Iso(old), Iso(newDue), reason));
        await reminders.PlanForTaskAsync(task);
    }

    public async Task PlanStartAsync(Guid id, DateTime? start, string? reason = null)
    {
        var task = await Require(id);
        DateTime? old = null;
        await impact.TrackAsync(task.Id, reason, async () =>
        {
            old = task.PlanStart(start, clock.UtcNow);
            await tasks.SaveAsync(task);
        });
        await events.AddAsync(TaskEvent.Record(task.Id, TaskEventKind.PlannedStartChanged, clock.UtcNow,
            Iso(old), Iso(start), reason));
    }

    public async Task<LinkResult> LinkAsync(Guid from, Guid to, LinkType type, int lagDays = 0, DateTime? expectedAt = null)
    {
        await Require(from);
        await Require(to);
        var graph = await impact.LoadGraphAsync();
        if (type != LinkType.Related && graph.WouldCreateCycle(from, to))
            return LinkResult.WouldLoop(graph.PathBetween(to, from));

        var link = TaskLink.Create(from, to, type, clock.UtcNow, lagDays, expectedAt);
        await impact.TrackAsync(from, "Dependency added", () => links.SaveAsync(link));
        await events.AddAsync(TaskEvent.Record(to, TaskEventKind.LinkAdded, clock.UtcNow, newValue: from.ToString()));
        return LinkResult.Ok(link);
    }

    public async Task UnlinkAsync(Guid linkId)
    {
        var link = await links.GetAsync(linkId) ?? throw new DomainException("That link no longer exists.");
        if (link.IsDeleted) return;
        await impact.TrackAsync(link.FromTaskId, "Dependency removed", async () =>
        {
            link.Delete(clock.UtcNow);
            await links.SaveAsync(link);
        });
        await events.AddAsync(TaskEvent.Record(link.ToTaskId, TaskEventKind.LinkRemoved, clock.UtcNow,
            oldValue: link.FromTaskId.ToString()));
    }

    public async Task DeleteAsync(Guid id)
    {
        var task = await Require(id);
        await impact.TrackAsync(task.Id, "Deleted", async () =>
        {
            task.Delete(clock.UtcNow);
            await tasks.SaveAsync(task);
            // Links to a deleted task would linger in the graph tables otherwise
            foreach (var l in await links.GetForTasksAsync([task.Id]))
            {
                l.Delete(clock.UtcNow);
                await links.SaveAsync(l);
            }
        });
        reminders.CancelForTask(task.Id);
    }

    /// <summary>"Does this fit my week?" Call before confirming a new task or promise.</summary>
    public async Task<CapacityCheck> CheckCapacityAsync(int? newTaskMinutes = null, int meetingMinutes = 0)
    {
        var (from, to) = clock.LocalWeekUtc();
        var thisWeek = (await tasks.GetDueBetweenAsync(from, to)).Where(t => !t.IsDone);
        var overdue = (await tasks.GetOpenAsync()).Where(t => t.DueAt < from);
        return capacity.Check(thisWeek.Concat(overdue), CapacityGuard.RemainingWorkDays(clock.LocalToday()),
                              meetingMinutes, newTaskMinutes);
    }

    private async Task<TaskItem> Require(Guid id) =>
        await tasks.GetAsync(id) is { IsDeleted: false } t ? t : throw new DomainException("That task no longer exists.");

    private static string? Iso(DateTime? d) => d?.ToString("O", CultureInfo.InvariantCulture);
}
