namespace WorkOS.Core.Promises.Entities;

/// <summary>A promise you made to someone.</summary>
public class Commitment : Entity
{
    public string Person { get; set; } = "";
    public string What { get; set; } = "";
    public DateTime? DueAt { get; set; }
    public string? Source { get; set; }
    public CommitmentStatus Status { get; set; } = CommitmentStatus.Open;
    public string? RenegotiationNote { get; set; }
    public Guid? TaskId { get; set; }

    public bool IsOpen => !IsDeleted && Status == CommitmentStatus.Open;
    public bool IsOverdue(DateTime now) => IsOpen && DueAt is { } d && d < now;

    public static Commitment Create(string person, string what, DateTime now, DateTime? due = null, string? source = null)
    {
        if (string.IsNullOrWhiteSpace(what)) throw new DomainException("Say what you promised.");
        var c = new Commitment { Person = person.Trim(), What = what.Trim(), DueAt = due, Source = source };
        c.Stamp(now);
        return c;
    }

    public void Keep(DateTime now) { RequireOpen(); Status = CommitmentStatus.Kept; Stamp(now); }
    public void Break(DateTime now) { RequireOpen(); Status = CommitmentStatus.Broken; Stamp(now); }

    public void Renegotiate(DateTime newDue, string note, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(note)) throw new DomainException("Say what was agreed.");
        Status = CommitmentStatus.Open;        // still open, with a new date
        DueAt = newDue;
        RenegotiationNote = note.Trim();
        Stamp(now);
    }

    private void RequireOpen()
    {
        if (Status != CommitmentStatus.Open) throw new DomainException("This promise is already closed.");
    }
}
