using Microsoft.EntityFrameworkCore;
using ProjectManager.BuildingBlocks;
using ProjectManager.ProjectsService.Data;
using ProjectManager.ProjectsService.Models;

namespace ProjectManager.ProjectsService.Repositories;

public record ProjectFilter(string? Search, ProjectStatus? Status, ProjectPriority? Priority, IReadOnlyCollection<int>? Ids);

public interface IProjectRepository : IRepository<Project>
{
    Task<IReadOnlyList<Project>> SearchAsync(ProjectFilter filter, CancellationToken ct = default);
    Task<Project?> GetAsync(int id, CancellationToken ct = default);
}

public class ProjectRepository(ProjectsDbContext context)
    : EfRepository<Project, ProjectsDbContext>(context), IProjectRepository
{
    public async Task<IReadOnlyList<Project>> SearchAsync(ProjectFilter filter, CancellationToken ct = default)
    {
        var query = Set.AsNoTracking();
        if (filter.Ids is { Count: > 0 }) query = query.Where(p => filter.Ids.Contains(p.Id));
        if (filter.Status.HasValue) query = query.Where(p => p.Status == filter.Status);
        if (filter.Priority.HasValue) query = query.Where(p => p.Priority == filter.Priority);

        var list = await query.OrderByDescending(p => p.StartDate).ToListAsync(ct);
        if (string.IsNullOrWhiteSpace(filter.Search)) return list;

        var term = filter.Search.Trim();
        return list.Where(p => ContainsCi(p.Name, term) || ContainsCi(p.Description, term)).ToList();
    }

    public Task<Project?> GetAsync(int id, CancellationToken ct = default) =>
        Set.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
}
