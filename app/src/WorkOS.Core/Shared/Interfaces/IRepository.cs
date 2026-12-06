namespace WorkOS.Core.Shared.Interfaces;

public interface IRepository<T> where T : Entity
{
    Task<T?> GetAsync(Guid id);
    Task<List<T>> GetAllAsync();
    Task SaveAsync(T entity);                    // insert or update, and queue for sync
}
