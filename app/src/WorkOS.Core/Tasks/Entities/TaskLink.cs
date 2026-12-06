namespace WorkOS.Core.Tasks.Entities;

/// <summary>"From blocks To". WaitingOn means To waits on someone outside (From is their deliverable).</summary>
public class TaskLink : Entity
{
    public Guid FromTaskId { get; set; }
    public Guid ToTaskId { get; set; }
    public LinkType Type { get; set; }
    public int LagDays { get; set; }
    public DateTime? ExpectedAt { get; set; }         // for WaitingOn: the date they promised

    public bool AffectsSchedule => !IsDeleted && Type is LinkType.Blocks or LinkType.WaitingOn;

    public static TaskLink Create(Guid from, Guid to, LinkType type, DateTime now, int lagDays = 0, DateTime? expectedAt = null)
    {
        if (from == to) throw new DomainException("A task can't depend on itself.");
        if (lagDays < 0) throw new DomainException("Lag can't be negative.");
        var l = new TaskLink { FromTaskId = from, ToTaskId = to, Type = type, LagDays = lagDays, ExpectedAt = expectedAt };
        l.Stamp(now);
        return l;
    }
}
