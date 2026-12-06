using WorkOS.Core.Notes.Interfaces;
using WorkOS.Core.Reminders.Interfaces;
using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Notes.Logic;

/// <summary>
/// The on-device backup for follow-up nudges: run when the app comes to the foreground.
/// The server sends the same ladder as push notifications while the app is closed.
/// </summary>
public class FollowUpService(INoteItemRepository items, INoteRepository notes, FollowUpPlanner planner,
                             IReminderScheduler scheduler, IClock clock)
{
    private DateTime _countDay;
    private int _sentToday;

    public async Task<int> RunDueAsync()
    {
        var today = clock.LocalToday();
        if (today != _countDay) { _countDay = today; _sentToday = 0; }

        var due = await items.GetDueFollowUpsAsync(clock.UtcNow);
        if (due.Count == 0) return 0;

        var noteMap = new Dictionary<Guid, Note>();
        foreach (var id in due.Select(i => i.NoteId).Distinct())
            if (await notes.GetAsync(id) is { IsDeleted: false } n) noteMap[id] = n;

        var batches = planner.DueBatches(due, noteMap, _sentToday).ToList();
        foreach (var batch in batches)
        {
            await scheduler.ScheduleAsync($"nudge:{batch.Note.Id}", batch.Note.Title, batch.Message,
                clock.UtcNow.AddSeconds(5), $"triage/{batch.Note.Id}");
            foreach (var item in batch.Items)
            {
                item.Nudged(planner.NextFollowUp(item.NudgeCount + 1), clock.UtcNow);
                await items.SaveAsync(item);
            }
            _sentToday++;
        }
        return batches.Count;
    }

}
