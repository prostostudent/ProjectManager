using Microsoft.EntityFrameworkCore;

namespace ProjectManager.BuildingBlocks;

/// <summary>Узагальнений репозиторій (патерн Repository) — базові CRUD-операції над сутністю.</summary>
public interface IRepository<TEntity> where TEntity : class
{
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken ct = default);
    Task<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default);
    Task AddAsync(TEntity entity, CancellationToken ct = default);
    void Remove(TEntity entity);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Реалізація репозиторію на EF Core для будь-якого DbContext мікросервісу.</summary>
public class EfRepository<TEntity, TContext> : IRepository<TEntity>
    where TEntity : class
    where TContext : DbContext
{
    protected readonly TContext Context;
    protected readonly DbSet<TEntity> Set;

    public EfRepository(TContext context)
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

    public virtual void Remove(TEntity entity) => Set.Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => Context.SaveChangesAsync(ct);

    /// <summary>Пошук без урахування регістру (SQLite не змінює регістр кирилиці, тому — у пам'яті).</summary>
    public static bool ContainsCi(string? source, string term) =>
        source?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;
}
