namespace WorkOS.Core.Shared.Entities;

/// <summary>
/// Base for every stored thing. Ids are made on the device and kept by the server.
/// Times are always UTC. Whether a change has synced is a storage concern (the outbox), not ours.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }            // soft delete, so deletions can sync

    public bool IsDeleted => DeletedAt is not null;     // get-only: never stored

    public void Stamp(DateTime now)
    {
        now = ToMicroseconds(now);
        if (CreatedAt == default) CreatedAt = now;
        UpdatedAt = now;
    }

    public void Delete(DateTime now)
    {
        now = ToMicroseconds(now);
        DeletedAt = now;
        UpdatedAt = now;
    }

    /// <summary>
    /// The server (PostgreSQL) keeps microseconds; .NET keeps 100ns ticks. Version stamps are compared across
    /// both, so they're cut to microseconds here or an unchanged row would look newer on the device.
    /// </summary>
    public static DateTime ToMicroseconds(DateTime t) => new(t.Ticks - t.Ticks % 10, t.Kind);
}
