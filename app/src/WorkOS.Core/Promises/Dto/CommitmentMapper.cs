namespace WorkOS.Core.Promises.Dto;

public static class CommitmentMapper
{
    public static CommitmentDto ToDto(this Commitment c) =>
        new(c.Id, c.Person, c.What, c.DueAt, c.Source, c.Status, c.RenegotiationNote, c.TaskId,
            c.CreatedAt, c.UpdatedAt, c.DeletedAt);

    public static Commitment ToEntity(this CommitmentDto d) => new()
    {
        Id = d.Id, Person = d.Person, What = d.What, DueAt = d.DueAt, Source = d.Source, Status = d.Status,
        RenegotiationNote = d.RenegotiationNote, TaskId = d.TaskId,
        CreatedAt = d.CreatedAt, UpdatedAt = d.UpdatedAt, DeletedAt = d.DeletedAt
    };
}
