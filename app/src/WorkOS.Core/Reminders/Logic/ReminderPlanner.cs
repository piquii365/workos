using WorkOS.Core.Notes.Interfaces;
using WorkOS.Core.Promises.Interfaces;
using WorkOS.Core.Reminders.Interfaces;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Tasks.Interfaces;

namespace WorkOS.Core.Reminders.Logic;

/// <summary>One place decides which local reminders exist, so they never drift out of step with the data.</summary>
public class ReminderPlanner(IReminderScheduler scheduler, ITaskRepository tasks, ICommitmentRepository commitments,
                             INoteRepository notes, INoteItemRepository noteItems, IClock clock)
{
    public static readonly TimeSpan TaskLeadTime = TimeSpan.FromHours(2);
    public static readonly TimeSpan PromiseLeadTime = TimeSpan.FromHours(3);

    public static string TaskKey(Guid id) => $"task:{id}";
    public static string PromiseKey(Guid id) => $"promise:{id}";
    public static string NoteKey(Guid id) => $"note:{id}";

    public async Task PlanForTaskAsync(TaskItem t)
    {
        CancelForTask(t.Id);
        if (t.IsDone || t.IsDeleted || t.DueAt is not { } due || due <= clock.UtcNow) return;
        await scheduler.ScheduleAsync(TaskKey(t.Id), t.Title, "Due soon", Soonest(due - TaskLeadTime), $"task/{t.Id}");
    }

    public async Task PlanForCommitmentAsync(Commitment c)
    {
        CancelForCommitment(c.Id);
        if (!c.IsOpen || c.DueAt is not { } due || due <= clock.UtcNow) return;
        await scheduler.ScheduleAsync(PromiseKey(c.Id), $"Promise to {c.Person}", c.What,
            Soonest(due - PromiseLeadTime), $"promise/{c.Id}");
    }

    /// <summary>
    /// One reminder per note, at its earliest open item's follow-up. Re-run whenever an item is decided:
    /// the guide cancelled "noteitem:{id}" keys that were never scheduled, so decided items kept nagging.
    /// </summary>
    public async Task PlanForNoteAsync(Note note)
    {
        scheduler.Cancel(NoteKey(note.Id));
        var first = (await noteItems.GetForNoteAsync(note.Id))
            .Where(i => i.IsOpenLoop && i.FollowUpAt is not null)
            .Min(i => i.FollowUpAt);
        if (first is { } when && !note.IsDeleted)
            await scheduler.ScheduleAsync(NoteKey(note.Id), note.Title, "Items still need a decision", Soonest(when), $"triage/{note.Id}");
    }

    public void CancelForTask(Guid id) => scheduler.Cancel(TaskKey(id));
    public void CancelForCommitment(Guid id) => scheduler.Cancel(PromiseKey(id));
    public void CancelForNote(Guid id) => scheduler.Cancel(NoteKey(id));

    /// <summary>After a sync: the server may have changed dates or closed things.</summary>
    public async Task ReplanAllAsync()
    {
        foreach (var t in await tasks.GetOpenAsync()) await PlanForTaskAsync(t);
        foreach (var c in await commitments.GetOpenAsync()) await PlanForCommitmentAsync(c);
        foreach (var noteId in (await noteItems.GetOpenLoopsAsync()).Select(i => i.NoteId).Distinct())
            if (await notes.GetAsync(noteId) is { } n) await PlanForNoteAsync(n);
    }

    // A reminder whose lead time has already passed still fires, just a minute from now
    private DateTime Soonest(DateTime whenUtc)
    {
        var earliest = clock.UtcNow.AddMinutes(1);
        return whenUtc < earliest ? earliest : whenUtc;
    }
}
