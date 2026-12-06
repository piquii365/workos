namespace WorkOS.Core.Shared.Interfaces;

public interface IClock
{
    DateTime UtcNow { get; }
    TimeZoneInfo LocalZone { get; }      // the user's zone; used only for display and "what day is it"
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
    public TimeZoneInfo LocalZone => TimeZoneInfo.Local;
}

public static class ClockExtensions
{
    public static DateTime LocalNow(this IClock clock) =>
        TimeZoneInfo.ConvertTimeFromUtc(clock.UtcNow, clock.LocalZone);

    public static DateTime LocalToday(this IClock clock) => clock.LocalNow().Date;

    /// <summary>A wall-clock time on a local date, as UTC (handles daylight saving).</summary>
    public static DateTime LocalToUtc(this IClock clock, DateTime localDate, TimeSpan timeOfDay) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localDate.Date + timeOfDay, DateTimeKind.Unspecified), clock.LocalZone);

    /// <summary>[start, end) of the local week (Monday to Sunday) that contains now, in UTC.</summary>
    public static (DateTime FromUtc, DateTime ToUtc) LocalWeekUtc(this IClock clock)
    {
        var today = clock.LocalToday();
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        return (clock.LocalToUtc(monday, TimeSpan.Zero), clock.LocalToUtc(monday.AddDays(7), TimeSpan.Zero));
    }
}
