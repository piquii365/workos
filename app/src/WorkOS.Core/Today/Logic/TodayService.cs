using WorkOS.Core.Notes.Interfaces;
using WorkOS.Core.Promises.Interfaces;
using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Tasks.Interfaces;

namespace WorkOS.Core.Today.Logic;

public record TodaySummary(List<TaskItem> Overdue, List<TaskItem> DueToday, List<Commitment> PromisesDue,
                           int OpenPromises, int OpenLoops, int OldLoops);

/// <summary>What the Today screen shows. Read-only.</summary>
public class TodayService(ITaskRepository tasks, ICommitmentRepository commitments, INoteItemRepository items, IClock clock)
{
    public async Task<TodaySummary> GetAsync()
    {
        var now = clock.UtcNow;
        var startOfDay = clock.LocalToUtc(clock.LocalToday(), TimeSpan.Zero);
        var endOfDay = startOfDay.AddDays(1);

        var open = await tasks.GetOpenAsync();
        var promises = await commitments.GetOpenAsync();
        var loops = await items.GetOpenLoopsAsync();

        return new TodaySummary(
            Overdue: open.Where(t => t.DueAt < startOfDay).OrderBy(t => t.DueAt).ToList(),
            DueToday: open.Where(t => t.DueAt >= startOfDay && t.DueAt < endOfDay).OrderBy(t => t.DueAt).ToList(),
            PromisesDue: promises.Where(c => c.DueAt < endOfDay).OrderBy(c => c.DueAt).ToList(),
            OpenPromises: promises.Count,
            OpenLoops: loops.Count,
            OldLoops: loops.Count(i => now - i.CreatedAt > TimeSpan.FromDays(7)));
    }
}
