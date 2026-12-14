using Microsoft.EntityFrameworkCore;
using ProjectManager.BuildingBlocks;
using ProjectManager.EmployeesService.Data;
using ProjectManager.EmployeesService.Models;

namespace ProjectManager.EmployeesService.Repositories;

public record EmployeeFilter(string? Search, Department? Department, bool? IsActive, IReadOnlyCollection<int>? Ids);

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<IReadOnlyList<Employee>> SearchAsync(EmployeeFilter filter, CancellationToken ct = default);
    Task<Employee?> GetAsync(int id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, int? exceptId = null, CancellationToken ct = default);
}

public class EmployeeRepository(EmployeesDbContext context)
    : EfRepository<Employee, EmployeesDbContext>(context), IEmployeeRepository
{
    public async Task<IReadOnlyList<Employee>> SearchAsync(EmployeeFilter filter, CancellationToken ct = default)
    {
        var query = Set.AsNoTracking();
        if (filter.Ids is { Count: > 0 }) query = query.Where(e => filter.Ids.Contains(e.Id));
        if (filter.Department.HasValue) query = query.Where(e => e.Department == filter.Department);
        if (filter.IsActive.HasValue) query = query.Where(e => e.IsActive == filter.IsActive);

        var list = await query.OrderBy(e => e.LastName).ThenBy(e => e.FirstName).ToListAsync(ct);
        if (string.IsNullOrWhiteSpace(filter.Search)) return list;

        var term = filter.Search.Trim();
        return list.Where(e => ContainsCi(e.FirstName, term) || ContainsCi(e.LastName, term) ||
                               ContainsCi(e.Email, term) || ContainsCi(e.Position, term)).ToList();
    }

    public Task<Employee?> GetAsync(int id, CancellationToken ct = default) =>
        Set.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<bool> EmailExistsAsync(string email, int? exceptId = null, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return Set.AnyAsync(e => e.Email.ToLower() == normalized && e.Id != (exceptId ?? 0), ct);
    }
}
