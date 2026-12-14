using Microsoft.EntityFrameworkCore;
using ProjectManager.Api.Data;
using ProjectManager.Api.Models;

namespace ProjectManager.Api.Repositories;

/// <summary>Фільтри списку співробітників.</summary>
public record EmployeeFilter(string? Search, Department? Department, bool? IsActive);

/// <summary>Фільтри списку проєктів.</summary>
public record ProjectFilter(string? Search, ProjectStatus? Status, ProjectPriority? Priority);

// ---------------- Співробітники ----------------

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<IReadOnlyList<Employee>> SearchAsync(EmployeeFilter filter, CancellationToken ct = default);
    Task<Employee?> GetWithProjectsAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, int? exceptId = null, CancellationToken ct = default);
}

public class EmployeeRepository : Repository<Employee>, IEmployeeRepository
{
    public EmployeeRepository(ApiDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Employee>> SearchAsync(EmployeeFilter filter, CancellationToken ct = default)
    {
        var query = Set.Include(e => e.Assignments).AsNoTracking();
        if (filter.Department.HasValue) query = query.Where(e => e.Department == filter.Department);
        if (filter.IsActive.HasValue) query = query.Where(e => e.IsActive == filter.IsActive);

        var list = await query.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ToListAsync(ct);

        // Пошук без урахування регістру виконується в пам'яті: SQLite не змінює регістр кирилиці.
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            list = list.Where(e =>
                    Contains(e.FirstName, term) || Contains(e.LastName, term) ||
                    Contains(e.Email, term) || Contains(e.Position, term))
                .ToList();
        }
        return list;
    }

    public Task<Employee?> GetWithProjectsAsync(int id, CancellationToken ct = default) =>
        Set.Include(e => e.Assignments).ThenInclude(a => a.Project)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => Set.AnyAsync(e => e.Id == id, ct);

    public Task<bool> EmailExistsAsync(string email, int? exceptId = null, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Set.AnyAsync(e => e.Email.ToLower() == normalized && e.Id != (exceptId ?? 0), ct);
    }

    internal static bool Contains(string? source, string term) =>
        source?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;
}

// ---------------- Проєкти ----------------

public interface IProjectRepository : IRepository<Project>
{
    Task<IReadOnlyList<Project>> SearchAsync(ProjectFilter filter, CancellationToken ct = default);
    Task<Project?> GetWithTeamAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
}

public class ProjectRepository : Repository<Project>, IProjectRepository
{
    public ProjectRepository(ApiDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Project>> SearchAsync(ProjectFilter filter, CancellationToken ct = default)
    {
        var query = Set.Include(p => p.Assignments).AsNoTracking();
        if (filter.Status.HasValue) query = query.Where(p => p.Status == filter.Status);
        if (filter.Priority.HasValue) query = query.Where(p => p.Priority == filter.Priority);

        var list = await query.OrderByDescending(p => p.StartDate).ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            list = list.Where(p => EmployeeRepository.Contains(p.Name, term) || EmployeeRepository.Contains(p.Description, term)).ToList();
        }
        return list;
    }

    public Task<Project?> GetWithTeamAsync(int id, CancellationToken ct = default) =>
        Set.Include(p => p.Assignments).ThenInclude(a => a.Employee)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => Set.AnyAsync(p => p.Id == id, ct);
}

// ---------------- Призначення (складений ключ EmployeeId + ProjectId) ----------------

public interface IAssignmentRepository : IRepository<ProjectAssignment>
{
    Task<IReadOnlyList<ProjectAssignment>> GetByProjectAsync(int projectId, CancellationToken ct = default);
    Task<ProjectAssignment?> GetAsync(int projectId, int employeeId, CancellationToken ct = default);
    Task<bool> ExistsAsync(int projectId, int employeeId, CancellationToken ct = default);
}

public class AssignmentRepository : Repository<ProjectAssignment>, IAssignmentRepository
{
    public AssignmentRepository(ApiDbContext context) : base(context)
    {
    }

    public override async Task<IReadOnlyList<ProjectAssignment>> GetAllAsync(CancellationToken ct = default) =>
        await WithDetails().ToListAsync(ct);

    public async Task<IReadOnlyList<ProjectAssignment>> GetByProjectAsync(int projectId, CancellationToken ct = default) =>
        await WithDetails()
            .Where(a => a.ProjectId == projectId)
            .OrderBy(a => a.Employee!.LastName)
            .ToListAsync(ct);

    /// <summary>Призначення з даними співробітника та проєкту (відстежується EF — можна змінювати).</summary>
    public Task<ProjectAssignment?> GetAsync(int projectId, int employeeId, CancellationToken ct = default) =>
        Set.Include(a => a.Employee).Include(a => a.Project)
            .FirstOrDefaultAsync(a => a.ProjectId == projectId && a.EmployeeId == employeeId, ct);

    public Task<bool> ExistsAsync(int projectId, int employeeId, CancellationToken ct = default) =>
        Set.AnyAsync(a => a.ProjectId == projectId && a.EmployeeId == employeeId, ct);

    private IQueryable<ProjectAssignment> WithDetails() =>
        Set.Include(a => a.Employee).Include(a => a.Project).AsNoTracking();
}
