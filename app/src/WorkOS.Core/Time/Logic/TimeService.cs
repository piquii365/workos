using WorkOS.Core.Shared.Interfaces;
using WorkOS.Core.Time.Interfaces;

namespace WorkOS.Core.Time.Logic;

/// <summary>The timer: one running entry at a time.</summary>
public class TimeService(ITimeEntryRepository entries, IClock clock)
{
    public Task<TimeEntry?> GetRunningAsync() => entries.GetRunningAsync();

    public async Task<TimeEntry> StartAsync(Guid? taskId)
    {
        await StopAsync();
        var e = TimeEntry.Begin(taskId, clock.UtcNow);
        await entries.SaveAsync(e);
        return e;
    }

    public async Task<TimeEntry?> StopAsync()
    {
        if (await entries.GetRunningAsync() is not { } running) return null;
        running.Stop(clock.UtcNow);
        await entries.SaveAsync(running);
        return running;
    }

    public async Task<TimeSpan> TotalTodayAsync()
    {
        var from = clock.LocalToUtc(clock.LocalToday(), TimeSpan.Zero);
        var list = await entries.GetBetweenAsync(from, from.AddDays(1));
        return TimeSpan.FromTicks(list.Sum(e => e.Duration(clock.UtcNow).Ticks));
    }
}
