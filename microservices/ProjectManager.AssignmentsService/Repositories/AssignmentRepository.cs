using Microsoft.EntityFrameworkCore;
using ProjectManager.AssignmentsService.Data;
using ProjectManager.AssignmentsService.Models;
using ProjectManager.BuildingBlocks;

namespace ProjectManager.AssignmentsService.Repositories;

public interface IAssignmentRepository : IRepository<ProjectAssignment>
{
    Task<IReadOnlyList<ProjectAssignment>> GetByProjectAsync(int projectId, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectAssignment>> GetByEmployeeAsync(int employeeId, CancellationToken ct = default);
    Task<ProjectAssignment?> GetAsync(int projectId, int employeeId, CancellationToken ct = default);
    Task<bool> ExistsAsync(int projectId, int employeeId, CancellationToken ct = default);
    Task<int> RemoveByEmployeeAsync(int employeeId, CancellationToken ct = default);
    Task<int> RemoveByProjectAsync(int projectId, CancellationToken ct = default);
}

public class AssignmentRepository(AssignmentsDbContext context)
    : EfRepository<ProjectAssignment, AssignmentsDbContext>(context), IAssignmentRepository
{
    public async Task<IReadOnlyList<ProjectAssignment>> GetByProjectAsync(int projectId, CancellationToken ct = default) =>
        await Set.AsNoTracking().Where(a => a.ProjectId == projectId).ToListAsync(ct);

    public async Task<IReadOnlyList<ProjectAssignment>> GetByEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        await Set.AsNoTracking().Where(a => a.EmployeeId == employeeId).ToListAsync(ct);

    public Task<ProjectAssignment?> GetAsync(int projectId, int employeeId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(a => a.ProjectId == projectId && a.EmployeeId == employeeId, ct);

    public Task<bool> ExistsAsync(int projectId, int employeeId, CancellationToken ct = default) =>
        Set.AnyAsync(a => a.ProjectId == projectId && a.EmployeeId == employeeId, ct);

    public Task<int> RemoveByEmployeeAsync(int employeeId, CancellationToken ct = default) =>
        Set.Where(a => a.EmployeeId == employeeId).ExecuteDeleteAsync(ct);

    public Task<int> RemoveByProjectAsync(int projectId, CancellationToken ct = default) =>
        Set.Where(a => a.ProjectId == projectId).ExecuteDeleteAsync(ct);
}
