using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Time.Interfaces;

public interface ITimeEntryRepository : IRepository<TimeEntry>
{
    Task<TimeEntry?> GetRunningAsync();
    Task<List<TimeEntry>> GetBetweenAsync(DateTime fromUtc, DateTime toUtc);
}
