namespace WorkOS.Core.Time.Dto;

public static class TimeEntryMapper
{
    public static TimeEntryDto ToDto(this TimeEntry e) =>
        new(e.Id, e.TaskId, e.StartedAt, e.EndedAt, e.Source, e.CreatedAt, e.UpdatedAt, e.DeletedAt);

    public static TimeEntry ToEntity(this TimeEntryDto d) => new()
    {
        Id = d.Id, TaskId = d.TaskId, StartedAt = d.StartedAt, EndedAt = d.EndedAt, Source = d.Source,
        CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt, DeletedAt = d.DeletedAt
    };
}
