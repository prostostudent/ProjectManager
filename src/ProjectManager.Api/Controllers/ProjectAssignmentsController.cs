using Microsoft.AspNetCore.Mvc;
using ProjectManager.Api.Dtos;
using ProjectManager.Api.Models;
using ProjectManager.Api.Repositories;

namespace ProjectManager.Api.Controllers;

/// <summary>
/// Команда проєкту: призначення співробітників (зв'язок багато-до-багатьох).
/// Залежний ресурс за конвенцією /api/{principal}/{id}/{dependent}.
/// </summary>
[Route("api/projects/{projectId:int}/assignments")]
[Tags("Призначення")]
public class ProjectAssignmentsController : ApiControllerBase
{
    private readonly IAssignmentRepository _assignments;
    private readonly IProjectRepository _projects;
    private readonly IEmployeeRepository _employees;

    public ProjectAssignmentsController(IAssignmentRepository assignments, IProjectRepository projects, IEmployeeRepository employees)
    {
        _assignments = assignments;
        _projects = projects;
        _employees = employees;
    }

    /// <summary>Команда проєкту.</summary>
    /// <response code="200">Перелік призначень.</response>
    /// <response code="404">Проєкту не існує.</response>
    [HttpGet]
    [ProducesResponseType<List<AssignmentDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<AssignmentDto>>> GetAll(int projectId, CancellationToken ct)
    {
        if (!await _projects.ExistsAsync(projectId, ct)) return NotFoundProblem($"Проєкт з id={projectId} не знайдено.");
        return (await _assignments.GetByProjectAsync(projectId, ct)).Select(a => a.ToDto()).ToList();
    }

    /// <summary>Призначення конкретного співробітника до проєкту.</summary>
    /// <response code="200">Знайдено.</response>
    /// <response code="404">Співробітника не призначено до проєкту.</response>
    [HttpGet("{employeeId:int}")]
    [ProducesResponseType<AssignmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssignmentDto>> Get(int projectId, int employeeId, CancellationToken ct)
    {
        var assignment = await _assignments.GetAsync(projectId, employeeId, ct);
        if (assignment is null) return NotFoundProblem(NotAssigned(projectId, employeeId));
        return assignment.ToDto();
    }

    /// <summary>Призначення співробітника до проєкту.</summary>
    /// <response code="201">Створено.</response>
    /// <response code="400">Помилки валідації (зокрема співробітника не існує або він не працює).</response>
    /// <response code="404">Проєкту не існує.</response>
    /// <response code="409">Співробітника вже призначено до цього проєкту.</response>
    [HttpPost]
    [ProducesResponseType<AssignmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssignmentDto>> Create(int projectId, AssignmentCreateDto dto, CancellationToken ct)
    {
        if (!await _projects.ExistsAsync(projectId, ct)) return NotFoundProblem($"Проєкт з id={projectId} не знайдено.");

        var employeeId = dto.EmployeeId!.Value;
        var employee = await _employees.FindAsync([employeeId], ct);
        if (employee is null) return FieldError(nameof(dto.EmployeeId), $"Співробітника з id={employeeId} не знайдено.");
        if (!employee.IsActive) return FieldError(nameof(dto.EmployeeId), "Не можна призначити співробітника, який не працює.");

        if (await _assignments.ExistsAsync(projectId, employeeId, ct))
            return ConflictProblem("Цього співробітника вже призначено до проєкту.");

        await _assignments.AddAsync(new ProjectAssignment
        {
            ProjectId = projectId,
            EmployeeId = employeeId,
            Role = dto.Role.Trim(),
            AssignedDate = (dto.AssignedDate ?? DateTime.Today).AsDate(),
            AllocationPercent = dto.AllocationPercent!.Value
        }, ct);
        await _assignments.SaveChangesAsync(ct);

        var created = await _assignments.GetAsync(projectId, employeeId, ct);
        return CreatedAtAction(nameof(Get), new { projectId, employeeId }, created!.ToDto());
    }

    /// <summary>Зміна ролі, дати чи зайнятості.</summary>
    /// <response code="204">Зміни збережено.</response>
    /// <response code="400">Помилки валідації.</response>
    /// <response code="404">Співробітника не призначено до проєкту.</response>
    [HttpPut("{employeeId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int projectId, int employeeId, AssignmentUpdateDto dto, CancellationToken ct)
    {
        var assignment = await _assignments.FindAsync([employeeId, projectId], ct); // порядок полів складеного ключа
        if (assignment is null) return NotFoundProblem(NotAssigned(projectId, employeeId));

        assignment.Role = dto.Role.Trim();
        assignment.AssignedDate = dto.AssignedDate!.Value.AsDate();
        assignment.AllocationPercent = dto.AllocationPercent!.Value;
        await _assignments.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Зняття співробітника з проєкту.</summary>
    /// <response code="204">Видалено.</response>
    /// <response code="404">Співробітника не призначено до проєкту.</response>
    [HttpDelete("{employeeId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int projectId, int employeeId, CancellationToken ct)
    {
        var assignment = await _assignments.FindAsync([employeeId, projectId], ct);
        if (assignment is null) return NotFoundProblem(NotAssigned(projectId, employeeId));

        _assignments.Remove(assignment);
        await _assignments.SaveChangesAsync(ct);
        return NoContent();
    }

    private static string NotAssigned(int projectId, int employeeId) =>
        $"Співробітника з id={employeeId} не призначено до проєкту з id={projectId}.";
}
