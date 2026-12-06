namespace WorkOS.Core.Tasks.Dto;

public static class TaskMapper
{
    public static TaskDto ToDto(this TaskItem t) => new(
        t.Id, t.SpaceId, t.ProjectId, t.ParentTaskId, t.SourceNoteItemId,
        t.Title, t.Notes, t.Status, t.Priority, t.EffortMinutes,
        t.PlannedStart, t.DueAt, t.StartedAt, t.DoneAt,
        t.ExternalParty, t.CreatedAt, t.UpdatedAt, t.DeletedAt);

    public static TaskItem ToEntity(this TaskDto d) => new()
    {
        Id = d.Id, SpaceId = d.SpaceId, ProjectId = d.ProjectId, ParentTaskId = d.ParentTaskId,
        SourceNoteItemId = d.SourceNoteItemId, Title = d.Title, Notes = d.Notes,
        Status = d.Status, Priority = d.Priority, EffortMinutes = d.EffortMinutes,
        PlannedStart = d.PlannedStart, DueAt = d.DueAt, StartedAt = d.StartedAt, DoneAt = d.DoneAt,
        ExternalParty = d.ExternalParty, CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt,
        DeletedAt = d.DeletedAt
    };
}

public static class TaskLinkMapper
{
    public static TaskLinkDto ToDto(this TaskLink l) =>
        new(l.Id, l.FromTaskId, l.ToTaskId, l.Type, l.LagDays, l.ExpectedAt, l.CreatedAt, l.UpdatedAt, l.DeletedAt);

    public static TaskLink ToEntity(this TaskLinkDto d) => new()
    {
        Id = d.Id, FromTaskId = d.FromTaskId, ToTaskId = d.ToTaskId, Type = d.Type, LagDays = d.LagDays,
        ExpectedAt = d.ExpectedAt, CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt, DeletedAt = d.DeletedAt
    };
}

public static class TaskEventMapper
{
    public static TaskEventDto ToDto(this TaskEvent e) =>
        new(e.Id, e.TaskId, e.Kind, e.OldValue, e.NewValue, e.Reason, e.CausedByTaskId, e.At,
            e.CreatedAt, e.UpdatedAt, e.DeletedAt);

    public static TaskEvent ToEntity(this TaskEventDto d) => new()
    {
        Id = d.Id, TaskId = d.TaskId, Kind = d.Kind, OldValue = d.OldValue, NewValue = d.NewValue,
        Reason = d.Reason, CausedByTaskId = d.CausedByTaskId, At = d.At,
        CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt, DeletedAt = d.DeletedAt
    };
}
