using Microsoft.AspNetCore.Mvc;
using ProjectManager.AssignmentsService.Repositories;
using ProjectManager.BuildingBlocks;

namespace ProjectManager.AssignmentsService.Controllers;

/// <summary>
/// Службові операції для інших мікросервісів: прибирання призначень після видалення співробітника або проєкту.
/// API Gateway не публікує маршрути /internal, тому ззовні вони недоступні; у Swagger їх приховано.
/// </summary>
[Route("internal")]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalController(IAssignmentRepository assignments, ILogger<InternalController> logger) : ApiControllerBase
{
    [HttpDelete("employees/{employeeId:int}/assignments")]
    public async Task<IActionResult> RemoveForEmployee(int employeeId, CancellationToken ct)
    {
        var removed = await assignments.RemoveByEmployeeAsync(employeeId, ct);
        logger.LogInformation("Видалено {Count} призначень співробітника {EmployeeId}", removed, employeeId);
        return NoContent();
    }

    [HttpDelete("projects/{projectId:int}/assignments")]
    public async Task<IActionResult> RemoveForProject(int projectId, CancellationToken ct)
    {
        var removed = await assignments.RemoveByProjectAsync(projectId, ct);
        logger.LogInformation("Видалено {Count} призначень проєкту {ProjectId}", removed, projectId);
        return NoContent();
    }
}
