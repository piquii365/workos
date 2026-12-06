namespace WorkOS.Core.Projects.Dto;

public static class SpaceMapper
{
    public static SpaceDto ToDto(this Space s) =>
        new(s.Id, s.Name, s.ColorHex, s.SortOrder, s.CreatedAt, s.UpdatedAt, s.DeletedAt);

    public static Space ToEntity(this SpaceDto d) => new()
    {
        Id = d.Id, Name = d.Name, ColorHex = d.ColorHex, SortOrder = d.SortOrder,
        CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt, DeletedAt = d.DeletedAt
    };
}

public static class ProjectMapper
{
    public static ProjectDto ToDto(this Project p) =>
        new(p.Id, p.SpaceId, p.Name, p.Deadline, p.Status, p.CreatedAt, p.UpdatedAt, p.DeletedAt);

    public static Project ToEntity(this ProjectDto d) => new()
    {
        Id = d.Id, SpaceId = d.SpaceId, Name = d.Name, Deadline = d.Deadline, Status = d.Status,
        CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt, DeletedAt = d.DeletedAt
    };
}
