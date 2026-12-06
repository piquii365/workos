namespace WorkOS.Core.Notes.Entities;

public class Note : Entity
{
    public Guid? SpaceId { get; set; }
    public Guid? ProjectId { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public NoteKind Kind { get; set; } = NoteKind.Quick;
    public NoteStatus Status { get; set; } = NoteStatus.Open;
    public string? MeetingWith { get; set; }
    public DateTime? MeetingAt { get; set; }
    public string? CalendarEventId { get; set; }

    public static Note Start(NoteKind kind, string title, DateTime now, string? meetingWith = null, Guid? projectId = null)
    {
        var n = new Note
        {
            Kind = kind,
            Title = string.IsNullOrWhiteSpace(title) ? (kind == NoteKind.Meeting ? "Meeting" : "Note") : title.Trim(),
            MeetingWith = meetingWith,
            ProjectId = projectId,
            MeetingAt = kind == NoteKind.Meeting ? now : null
        };
        n.Stamp(now);
        return n;
    }

    public void Edit(string body, DateTime now)
    {
        Body = body;
        Stamp(now);
    }

    public void Retitle(string title, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("A note needs a title.");
        Title = title.Trim();
        Stamp(now);
    }

    public void MarkTriaged(DateTime now)
    {
        Status = NoteStatus.Triaged;
        Stamp(now);
    }
}
