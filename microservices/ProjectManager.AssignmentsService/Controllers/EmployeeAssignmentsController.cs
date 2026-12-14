using Microsoft.AspNetCore.Mvc;
using ProjectManager.AssignmentsService.Clients;
using ProjectManager.AssignmentsService.Dtos;
using ProjectManager.AssignmentsService.Repositories;
using ProjectManager.BuildingBlocks;

namespace ProjectManager.AssignmentsService.Controllers;

/// <summary>Проєкти співробітника (той самий зв'язок з боку співробітника).</summary>
[Route("api/employees/{employeeId:int}/assignments")]
[Tags("Призначення")]
public class EmployeeAssignmentsController(
    IAssignmentRepository assignments,
    EmployeesClient employees,
    ProjectsClient projects,
    ILogger<EmployeeAssignmentsController> logger) : ApiControllerBase
{
    /// <summary>Проєкти, над якими працює співробітник.</summary>
    [HttpGet]
    [ProducesResponseType<List<EmployeeProjectDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<EmployeeProjectDto>>> GetProjects(int employeeId, CancellationToken ct)
    {
        if (await employees.GetAsync(employeeId, ct) is null)
            return NotFoundProblem($"Співробітника з id={employeeId} не знайдено.");

        var list = await assignments.GetByEmployeeAsync(employeeId, ct);
        var info = await projects.GetManyAsync(list.Select(a => a.ProjectId), ct).OrEmptyWhenUnavailable(logger);

        return list
            .Select(a => new EmployeeProjectDto
            {
                ProjectId = a.ProjectId,
                ProjectName = info.GetValueOrDefault(a.ProjectId)?.Name,
                Status = info.GetValueOrDefault(a.ProjectId)?.Status,
                Role = a.Role,
                AllocationPercent = a.AllocationPercent,
                AssignedDate = a.AssignedDate
            })
            .OrderByDescending(p => p.AssignedDate)
            .ToList();
    }
}
