namespace WorkOS.Core.Promises.Dto;

public record CommitmentDto(Guid Id, string Person, string What, DateTime? DueAt, string? Source,
    CommitmentStatus Status, string? RenegotiationNote, Guid? TaskId,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);
