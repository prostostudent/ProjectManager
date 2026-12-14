using Microsoft.AspNetCore.Mvc;
using ProjectManager.AssignmentsService.Clients;
using ProjectManager.AssignmentsService.Dtos;
using ProjectManager.AssignmentsService.Models;
using ProjectManager.AssignmentsService.Repositories;
using ProjectManager.BuildingBlocks;

namespace ProjectManager.AssignmentsService.Controllers;

/// <summary>Команда проєкту: призначення співробітників (зв'язок багато-до-багатьох).</summary>
[Route("api/projects/{projectId:int}/assignments")]
[Tags("Призначення")]
public class ProjectAssignmentsController(
    IAssignmentRepository assignments,
    EmployeesClient employees,
    ProjectsClient projects,
    ILogger<ProjectAssignmentsController> logger) : ApiControllerBase
{
    /// <summary>Команда проєкту.</summary>
    /// <remarks>
    /// Існування проєкту перевіряється в сервісі проєктів, імена співробітників беруться із сервісу співробітників.
    /// Якщо сервіс співробітників недоступний, список однаково повертається, але з employeeName = null.
    /// </remarks>
    [HttpGet]
    [ProducesResponseType<List<AssignmentDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<List<AssignmentDto>>> GetTeam(int projectId, CancellationToken ct)
    {
        var project = await projects.GetAsync(projectId, ct);
        if (project is null) return NotFoundProblem($"Проєкт з id={projectId} не знайдено.");

        var team = await assignments.GetByProjectAsync(projectId, ct);
        var names = await employees.GetManyAsync(team.Select(a => a.EmployeeId), ct).OrEmptyWhenUnavailable(logger);

        return team
            .Select(a => ToDto(a, names.GetValueOrDefault(a.EmployeeId)?.FullName, project.Name))
            .OrderBy(a => a.EmployeeName ?? string.Empty).ThenBy(a => a.EmployeeId)
            .ToList();
    }

    /// <summary>Призначення конкретного співробітника до проєкту.</summary>
    [HttpGet("{employeeId:int}")]
    [ProducesResponseType<AssignmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssignmentDto>> GetOne(int projectId, int employeeId, CancellationToken ct)
    {
        var assignment = await assignments.GetAsync(projectId, employeeId, ct);
        if (assignment is null) return NotFoundProblem($"Співробітник {employeeId} не призначений до проєкту {projectId}.");

        var employee = await employees.GetManyAsync([employeeId], ct).OrEmptyWhenUnavailable(logger);
        var project = await projects.GetManyAsync([projectId], ct).OrEmptyWhenUnavailable(logger);
        return ToDto(assignment, employee.GetValueOrDefault(employeeId)?.FullName, project.GetValueOrDefault(projectId)?.Name);
    }

    /// <summary>Призначення співробітника до проєкту.</summary>
    /// <remarks>Синхронно перевіряє через HTTP, що проєкт і співробітник існують, а співробітник працює.</remarks>
    /// <response code="201">Співробітника призначено.</response>
    /// <response code="400">Помилки валідації, співробітника не знайдено або він не працює.</response>
    /// <response code="404">Проєкт не знайдено.</response>
    /// <response code="409">Співробітник уже в команді проєкту.</response>
    /// <response code="503">Сервіс співробітників або проєктів недоступний.</response>
    [HttpPost]
    [ProducesResponseType<AssignmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<AssignmentDto>> Create(int projectId, AssignmentCreateDto dto, CancellationToken ct)
    {
        var project = await projects.GetAsync(projectId, ct);
        if (project is null) return NotFoundProblem($"Проєкт з id={projectId} не знайдено.");

        var employeeId = dto.EmployeeId!.Value;
        var employee = await employees.GetAsync(employeeId, ct);
        if (employee is null)
            return FieldError(nameof(dto.EmployeeId), $"Співробітника з id={employeeId} не знайдено.");
        if (!employee.IsActive)
            return FieldError(nameof(dto.EmployeeId), "Не можна призначити співробітника, який не працює.");
        if (await assignments.ExistsAsync(projectId, employeeId, ct))
            return ConflictProblem($"{employee.FullName} уже в команді проєкту «{project.Name}».");

        var assignment = new ProjectAssignment
        {
            ProjectId = projectId,
            EmployeeId = employeeId,
            Role = dto.Role.Trim(),
            AssignedDate = (dto.AssignedDate ?? DateTime.Today).AsDate(),
            AllocationPercent = dto.AllocationPercent!.Value
        };
        await assignments.AddAsync(assignment, ct);
        await assignments.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetOne), new { projectId, employeeId },
            ToDto(assignment, employee.FullName, project.Name));
    }

    /// <summary>Зміна ролі, дати або зайнятості.</summary>
    [HttpPut("{employeeId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int projectId, int employeeId, AssignmentUpdateDto dto, CancellationToken ct)
    {
        var assignment = await assignments.GetAsync(projectId, employeeId, ct);
        if (assignment is null) return NotFoundProblem($"Співробітник {employeeId} не призначений до проєкту {projectId}.");

        assignment.Role = dto.Role.Trim();
        assignment.AssignedDate = dto.AssignedDate!.Value.AsDate();
        assignment.AllocationPercent = dto.AllocationPercent!.Value;
        await assignments.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Зняття співробітника з проєкту.</summary>
    [HttpDelete("{employeeId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int projectId, int employeeId, CancellationToken ct)
    {
        var assignment = await assignments.GetAsync(projectId, employeeId, ct);
        if (assignment is null) return NotFoundProblem($"Співробітник {employeeId} не призначений до проєкту {projectId}.");

        assignments.Remove(assignment);
        await assignments.SaveChangesAsync(ct);
        return NoContent();
    }

    private static AssignmentDto ToDto(ProjectAssignment a, string? employeeName, string? projectName) => new()
    {
        EmployeeId = a.EmployeeId,
        EmployeeName = employeeName,
        ProjectId = a.ProjectId,
        ProjectName = projectName,
        Role = a.Role,
        AssignedDate = a.AssignedDate,
        AllocationPercent = a.AllocationPercent
    };
}
