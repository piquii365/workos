namespace WorkOS.Core.Time.Dto;

public record TimeEntryDto(Guid Id, Guid? TaskId, DateTime StartedAt, DateTime? EndedAt, TimeSource Source,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);
