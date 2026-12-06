namespace WorkOS.Core.Tasks.Entities;

/// <summary>A task. Named TaskItem so it never clashes with System.Threading.Tasks.Task.</summary>
public class TaskItem : Entity
{
    public Guid? SpaceId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? ParentTaskId { get; set; }
    public Guid? SourceNoteItemId { get; set; }        // the note line it came from
    public string Title { get; set; } = "";
    public string? Notes { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.Open;
    public Priority Priority { get; set; } = Priority.Normal;
    public int? EffortMinutes { get; set; }
    public DateTime? PlannedStart { get; set; }
    public DateTime? DueAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? DoneAt { get; set; }
    public string? ExternalParty { get; set; }         // set when someone else delivers this

    public bool IsDone => Status is TaskStatus.Done or TaskStatus.Dropped;
    public bool IsExternal => ExternalParty is not null;
    public bool IsOverdue(DateTime now) => !IsDone && DueAt is { } d && d < now;

    public static TaskItem Create(string title, DateTime now, Guid? projectId = null)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("A task needs a title.");
        var t = new TaskItem { Title = title.Trim(), ProjectId = projectId };
        t.Stamp(now);
        return t;
    }

    public void Rename(string title, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("A task needs a title.");
        Title = title.Trim();
        Stamp(now);
    }

    public void SetEffort(int? minutes, DateTime now)
    {
        if (minutes is < 0) throw new DomainException("Effort can't be negative.");
        EffortMinutes = minutes;
        Stamp(now);
    }

    public void Start(DateTime now)
    {
        if (IsDone) throw new DomainException("Reopen the task before starting it.");
        Status = TaskStatus.InProgress;
        StartedAt ??= now;
        Stamp(now);
    }

    public void Complete(DateTime now)
    {
        if (Status == TaskStatus.Done) return;
        Status = TaskStatus.Done;
        DoneAt = now;
        Stamp(now);
    }

    public void Reopen(DateTime now)
    {
        Status = TaskStatus.Open;
        DoneAt = null;
        Stamp(now);
    }

    public void Drop(DateTime now)
    {
        Status = TaskStatus.Dropped;
        Stamp(now);
    }

    /// <summary>Returns the old date so the service can record what changed.</summary>
    public DateTime? Reschedule(DateTime? newDue, DateTime now)
    {
        var old = DueAt;
        DueAt = newDue;
        Stamp(now);
        return old;
    }

    /// <summary>Returns the old date so the service can record what changed.</summary>
    public DateTime? PlanStart(DateTime? start, DateTime now)
    {
        var old = PlannedStart;
        PlannedStart = start;
        Stamp(now);
        return old;
    }
}
