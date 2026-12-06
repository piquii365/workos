namespace WorkOS.Core.Projects.Dto;

public record SpaceDto(Guid Id, string Name, string ColorHex, int SortOrder,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);

public record ProjectDto(Guid Id, Guid? SpaceId, string Name, DateTime? Deadline, ProjectStatus Status,
    DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt);
