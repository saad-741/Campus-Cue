using System.Linq.Expressions;

namespace CampusCue.Data.Repositories;

/// <summary>Provides common asynchronous data access operations for an entity.</summary>
public interface IRepository<T> where T : class
{
    IQueryable<T> Query(bool tracking = false);
    Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Remove(T entity);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
