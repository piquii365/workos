using SQLite;
using WorkOS.Core.Shared.Interfaces;

namespace WorkOS.Core.Shared.Dal;

/// <summary>Insert-or-update plus an outbox row, in one transaction. Reads skip soft-deleted rows.</summary>
public class Repository<T>(AppDatabase database) : IRepository<T> where T : Entity, new()
{
    protected Task<SQLiteAsyncConnection> Db => database.GetAsync();
    protected string Table { get; } = typeof(T).Name;

    public async Task<T?> GetAsync(Guid id) => Utc(await (await Db).FindAsync<T>(id));

    public async Task<List<T>> GetAllAsync() =>
        Utc(await (await Db).Table<T>().Where(x => x.DeletedAt == null).ToListAsync());

    public virtual async Task SaveAsync(T entity)
    {
        var db = await Db;
        await db.RunInTransactionAsync(conn =>
        {
            conn.InsertOrReplace(entity);
            Enqueue(conn, Table, entity.Id, entity.UpdatedAt);
        });
    }

    #pragma warning disable CA1000 // shared by the event repository and the sync store
    internal static void Enqueue(SQLiteConnection conn, string type, Guid id, DateTime changedAt) =>
        conn.Execute(
            "INSERT INTO OutboxEntry (Id, EntityType, EntityId, ChangedAt) VALUES (?, ?, ?, ?) " +
            "ON CONFLICT(EntityType, EntityId) DO UPDATE SET ChangedAt = excluded.ChangedAt",
            Guid.NewGuid(), type, id, changedAt);
    #pragma warning restore CA1000

    /// <summary>sqlite-net returns DateTimeKind.Unspecified; every stored time is UTC, so say so.</summary>
    protected static List<T> Utc(List<T> rows)
    {
        foreach (var r in rows) UtcKinds.Apply(r);
        return rows;
    }

    protected static T? Utc(T? row)
    {
        if (row is not null) UtcKinds.Apply(row);
        return row;
    }
}

internal static class UtcKinds
{
    private static readonly Dictionary<Type, System.Reflection.PropertyInfo[]> Cache = [];

    public static void Apply(object entity)
    {
        var type = entity.GetType();
        System.Reflection.PropertyInfo[] props;
        lock (Cache)
        {
            if (!Cache.TryGetValue(type, out props!))
                Cache[type] = props = type.GetProperties()
                    .Where(p => p.CanWrite && (p.PropertyType == typeof(DateTime) || p.PropertyType == typeof(DateTime?)))
                    .ToArray();
        }
        foreach (var p in props)
        {
            if (p.GetValue(entity) is DateTime d && d.Kind != DateTimeKind.Utc)
                p.SetValue(entity, DateTime.SpecifyKind(d, DateTimeKind.Utc));
        }
    }
}
