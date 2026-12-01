using System.Linq.Expressions;
using CampusCue.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusCue.Data.Repositories;

/// <summary>EF Core implementation of the common repository operations.</summary>
public class Repository<T>(ApplicationDbContext context) : IRepository<T> where T : class
{
    protected DbContext Context { get; } = context;
    protected DbSet<T> Set => Context.Set<T>();

    public IQueryable<T> Query(bool tracking = false)
        => tracking ? Set : Set.AsNoTracking();

    public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
        => await Set.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<T>> ListAsync(
        Expression<Func<T, bool>>? predicate = null,
        CancellationToken cancellationToken = default)
    {
        var query = Set.AsNoTracking();
        if (predicate is not null)
        {
            query = query.Where(predicate);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        => await Set.AddAsync(entity, cancellationToken);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => Context.SaveChangesAsync(cancellationToken);
}
