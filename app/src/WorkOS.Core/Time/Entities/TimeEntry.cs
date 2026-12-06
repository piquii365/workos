namespace WorkOS.Core.Time.Entities;

public class TimeEntry : Entity
{
    public Guid? TaskId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public TimeSource Source { get; set; }

    public bool IsRunning => EndedAt is null && !IsDeleted;
    public TimeSpan Duration(DateTime now) => (EndedAt ?? now) - StartedAt;

    public static TimeEntry Begin(Guid? taskId, DateTime now, TimeSource source = TimeSource.Timer)
    {
        var e = new TimeEntry { TaskId = taskId, StartedAt = now, Source = source };
        e.Stamp(now);
        return e;
    }

    public void Stop(DateTime now)
    {
        if (!IsRunning) return;
        EndedAt = now;
        Stamp(now);
    }
}
