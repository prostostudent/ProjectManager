using Microsoft.AspNetCore.Mvc;
using ProjectManager.BuildingBlocks;
using ProjectManager.ProjectsService.Clients;
using ProjectManager.ProjectsService.Dtos;
using ProjectManager.ProjectsService.Models;
using ProjectManager.ProjectsService.Repositories;

namespace ProjectManager.ProjectsService.Controllers;

/// <summary>CRUD-операції над проєктами.</summary>
[Route("api/projects")]
[Tags("Проєкти")]
public class ProjectsController(IProjectRepository projects, AssignmentsClient assignments) : ApiControllerBase
{
    /// <summary>Список проєктів.</summary>
    /// <param name="search">Пошук у назві та описі.</param>
    /// <param name="status">Фільтр за статусом.</param>
    /// <param name="priority">Фільтр за пріоритетом.</param>
    /// <param name="ids">Вибірка за ідентифікаторами (використовують інші сервіси): ?ids=1&amp;ids=2.</param>
    /// <param name="ct">Скасування запиту.</param>
    [HttpGet]
    [ProducesResponseType<List<ProjectDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ProjectDto>>> GetAll([FromQuery] string? search, [FromQuery] ProjectStatus? status,
        [FromQuery] ProjectPriority? priority, [FromQuery] int[]? ids, CancellationToken ct)
    {
        var list = await projects.SearchAsync(new ProjectFilter(search, status, priority, ids), ct);
        return list.Select(ProjectDto.From).ToList();
    }

    /// <summary>Проєкт за ідентифікатором. Команда проєкту — у сервісі призначень: /api/projects/{id}/assignments.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ProjectDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDto>> GetById(int id, CancellationToken ct)
    {
        var project = await projects.GetAsync(id, ct);
        if (project is null) return NotFoundProblem($"Проєкт з id={id} не знайдено.");
        return ProjectDto.From(project);
    }

    /// <summary>Створення проєкту.</summary>
    [HttpPost]
    [ProducesResponseType<ProjectDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProjectDto>> Create(ProjectInputDto dto, CancellationToken ct)
    {
        var project = new Project();
        dto.ApplyTo(project);
        await projects.AddAsync(project, ct);
        await projects.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = project.Id }, ProjectDto.From(project));
    }

    /// <summary>Зміна проєкту.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, ProjectInputDto dto, CancellationToken ct)
    {
        var project = await projects.FindAsync([id], ct);
        if (project is null) return NotFoundProblem($"Проєкт з id={id} не знайдено.");

        dto.ApplyTo(project);
        await projects.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Видалення проєкту; сервіс призначень отримує запит на видалення команди проєкту.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var project = await projects.FindAsync([id], ct);
        if (project is null) return NotFoundProblem($"Проєкт з id={id} не знайдено.");

        projects.Remove(project);
        await projects.SaveChangesAsync(ct);
        await assignments.RemoveProjectAssignmentsAsync(id, ct);
        return NoContent();
    }
}
