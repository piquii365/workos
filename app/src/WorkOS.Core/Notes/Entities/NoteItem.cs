namespace WorkOS.Core.Notes.Entities;

/// <summary>One marked line in a note that needs a decision: an open loop until resolved.</summary>
public class NoteItem : Entity
{
    public Guid NoteId { get; set; }
    public string Text { get; set; } = "";
    public NoteItemKind Kind { get; set; } = NoteItemKind.Action;
    public NoteItemStatus Status { get; set; } = NoteItemStatus.Open;
    public string? Person { get; set; }
    public Guid? TaskId { get; set; }
    public Guid? CommitmentId { get; set; }
    public string? Answer { get; set; }
    public DateTime? FollowUpAt { get; set; }
    public int NudgeCount { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public bool IsOpenLoop => !IsDeleted && Status == NoteItemStatus.Open;

    public void ResolveAsTask(Guid taskId, DateTime now) { Resolve(NoteItemStatus.BecameTask, now); TaskId = taskId; }
    public void ResolveAsPromise(Guid commitmentId, DateTime now) { Resolve(NoteItemStatus.BecamePromise, now); CommitmentId = commitmentId; }
    public void File(DateTime now) => Resolve(NoteItemStatus.Filed, now);
    public void Dismiss(DateTime now) => Resolve(NoteItemStatus.Dismissed, now);

    public void AnswerWith(string answer, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(answer)) throw new DomainException("Write the answer first.");
        Resolve(NoteItemStatus.Answered, now);
        Answer = answer.Trim();
    }

    public void Nudged(DateTime? next, DateTime now)
    {
        NudgeCount++;
        FollowUpAt = next;
        Stamp(now);
    }

    // Check before changing anything, so a refused call leaves the item untouched
    private void Resolve(NoteItemStatus status, DateTime now)
    {
        if (!IsOpenLoop) throw new DomainException("This item already has a decision.");
        Status = status;
        ResolvedAt = now;
        FollowUpAt = null;                    // off the reminder ladder
        Stamp(now);
    }
}
