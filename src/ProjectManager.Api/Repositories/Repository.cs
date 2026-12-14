using Microsoft.EntityFrameworkCore;
using ProjectManager.Api.Data;

namespace ProjectManager.Api.Repositories;

/// <summary>
/// Узагальнений репозиторій (патерн Repository): базові CRUD-операції над будь-якою сутністю.
/// Контролери працюють з інтерфейсами репозиторіїв і не залежать від EF Core напряму.
/// </summary>
public interface IRepository<TEntity> where TEntity : class
{
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Пошук за первинним ключем (для складеного ключа — кілька значень).</summary>
    Task<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default);

    Task AddAsync(TEntity entity, CancellationToken ct = default);
    void Update(TEntity entity);
    void Remove(TEntity entity);

    /// <summary>Збереження змін (одна транзакція для всіх операцій у межах запиту).</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Реалізація <see cref="IRepository{TEntity}"/> на EF Core.</summary>
public class Repository<TEntity> : IRepository<TEntity> where TEntity : class
{
    protected readonly ApiDbContext Context;
    protected readonly DbSet<TEntity> Set;

    public Repository(ApiDbContext context)
    {
        Context = context;
        Set = context.Set<TEntity>();
    }

    public virtual async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken ct = default) =>
        await Set.AsNoTracking().ToListAsync(ct);

    public virtual async Task<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default) =>
        await Set.FindAsync(keyValues, ct);

    public virtual async Task AddAsync(TEntity entity, CancellationToken ct = default) =>
        await Set.AddAsync(entity, ct);

    public virtual void Update(TEntity entity) => Set.Update(entity);

    public virtual void Remove(TEntity entity) => Set.Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => Context.SaveChangesAsync(ct);
}
