namespace WorkOS.Core.Tasks.Dto;

public record TaskDto(
    Guid Id, Guid? SpaceId, Guid? ProjectId, Guid? ParentTaskId, Guid? SourceNoteItemId,
    string Title, string? Notes, TaskStatus Status, Priority Priority, int? EffortMinutes,
    DateTime? PlannedStart, DateTime? DueAt, DateTime? StartedAt, DateTime? DoneAt,
    string? ExternalParty, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);

public record TaskLinkDto(Guid Id, Guid FromTaskId, Guid ToTaskId, LinkType Type, int LagDays,
    DateTime? ExpectedAt, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);

public record TaskEventDto(Guid Id, Guid TaskId, TaskEventKind Kind, string? OldValue, string? NewValue,
    string? Reason, Guid? CausedByTaskId, DateTime At, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);
