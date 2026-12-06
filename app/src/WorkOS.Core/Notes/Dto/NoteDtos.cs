namespace WorkOS.Core.Notes.Dto;

public record NoteDto(Guid Id, Guid? SpaceId, Guid? ProjectId, string Title, string Body, NoteKind Kind,
    NoteStatus Status, string? MeetingWith, DateTime? MeetingAt, string? CalendarEventId,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);

public record NoteItemDto(Guid Id, Guid NoteId, string Text, NoteItemKind Kind, NoteItemStatus Status,
    string? Person, Guid? TaskId, Guid? CommitmentId, string? Answer, DateTime? FollowUpAt,
    int NudgeCount, DateTime? ResolvedAt, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);
