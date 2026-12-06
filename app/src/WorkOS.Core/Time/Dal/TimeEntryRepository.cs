using WorkOS.Core.Shared.Dal;
using WorkOS.Core.Time.Interfaces;

namespace WorkOS.Core.Time.Dal;

public class TimeEntryRepository(AppDatabase db) : Repository<TimeEntry>(db), ITimeEntryRepository
{
    public async Task<TimeEntry?> GetRunningAsync() =>
        Utc(await (await Db).Table<TimeEntry>().Where(e => e.DeletedAt == null && e.EndedAt == null)
            .OrderByDescending(e => e.StartedAt).FirstOrDefaultAsync());

    public async Task<List<TimeEntry>> GetBetweenAsync(DateTime fromUtc, DateTime toUtc) =>
        Utc(await (await Db).Table<TimeEntry>()
            .Where(e => e.DeletedAt == null && e.StartedAt < toUtc && (e.EndedAt == null || e.EndedAt > fromUtc))
            .ToListAsync());
}
