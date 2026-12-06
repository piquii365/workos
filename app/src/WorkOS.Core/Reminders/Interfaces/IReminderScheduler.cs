namespace WorkOS.Core.Reminders.Interfaces;

public interface IReminderScheduler
{
    Task<bool> RequestPermissionAsync();
    Task ScheduleAsync(string key, string title, string body, DateTime whenUtc, string? deepLink = null);
    void Cancel(string key);
}
