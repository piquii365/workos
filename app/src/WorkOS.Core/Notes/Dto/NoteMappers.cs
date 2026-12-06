namespace WorkOS.Core.Notes.Dto;

public static class NoteMapper
{
    public static NoteDto ToDto(this Note n) =>
        new(n.Id, n.SpaceId, n.ProjectId, n.Title, n.Body, n.Kind, n.Status, n.MeetingWith, n.MeetingAt,
            n.CalendarEventId, n.CreatedAt, n.UpdatedAt, n.DeletedAt);

    public static Note ToEntity(this NoteDto d) => new()
    {
        Id = d.Id, SpaceId = d.SpaceId, ProjectId = d.ProjectId, Title = d.Title, Body = d.Body, Kind = d.Kind,
        Status = d.Status, MeetingWith = d.MeetingWith, MeetingAt = d.MeetingAt, CalendarEventId = d.CalendarEventId,
        CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt, DeletedAt = d.DeletedAt
    };
}

public static class NoteItemMapper
{
    public static NoteItemDto ToDto(this NoteItem i) =>
        new(i.Id, i.NoteId, i.Text, i.Kind, i.Status, i.Person, i.TaskId, i.CommitmentId, i.Answer,
            i.FollowUpAt, i.NudgeCount, i.ResolvedAt, i.CreatedAt, i.UpdatedAt, i.DeletedAt);

    public static NoteItem ToEntity(this NoteItemDto d) => new()
    {
        Id = d.Id, NoteId = d.NoteId, Text = d.Text, Kind = d.Kind, Status = d.Status, Person = d.Person,
        TaskId = d.TaskId, CommitmentId = d.CommitmentId, Answer = d.Answer, FollowUpAt = d.FollowUpAt,
        NudgeCount = d.NudgeCount, ResolvedAt = d.ResolvedAt,
        CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt, DeletedAt = d.DeletedAt
    };
}
