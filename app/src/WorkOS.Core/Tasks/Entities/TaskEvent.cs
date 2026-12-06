namespace WorkOS.Core.Tasks.Entities;

/// <summary>Append-only history: written once, never edited.</summary>
public class TaskEvent : Entity
{
    public Guid TaskId { get; set; }
    public TaskEventKind Kind { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? Reason { get; set; }
    public Guid? CausedByTaskId { get; set; }
    public DateTime At { get; set; }

    public static TaskEvent Record(Guid taskId, TaskEventKind kind, DateTime now,
        string? oldValue = null, string? newValue = null, string? reason = null, Guid? causedBy = null)
    {
        var e = new TaskEvent
        {
            TaskId = taskId, Kind = kind, OldValue = oldValue, NewValue = newValue,
            Reason = reason, CausedByTaskId = causedBy, At = now
        };
        e.Stamp(now);
        return e;
    }
}
