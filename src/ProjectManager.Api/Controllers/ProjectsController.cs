using Microsoft.AspNetCore.Mvc;
using ProjectManager.Api.Dtos;
using ProjectManager.Api.Models;
using ProjectManager.Api.Repositories;

namespace ProjectManager.Api.Controllers;

/// <summary>CRUD-операції над проєктами.</summary>
[Route("api/projects")]
[Tags("Проєкти")]
public class ProjectsController : ApiControllerBase
{
    private readonly IProjectRepository _projects;

    public ProjectsController(IProjectRepository projects)
    {
        _projects = projects;
    }

    /// <summary>Список проєктів.</summary>
    /// <param name="search">Пошук у назві та описі (без урахування регістру).</param>
    /// <param name="status">Фільтр за статусом.</param>
    /// <param name="priority">Фільтр за пріоритетом.</param>
    /// <param name="ct">Скасування запиту.</param>
    [HttpGet]
    [ProducesResponseType<List<ProjectDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ProjectDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] ProjectStatus? status, [FromQuery] ProjectPriority? priority, CancellationToken ct)
    {
        var projects = await _projects.SearchAsync(new ProjectFilter(search, status, priority), ct);
        return projects.Select(p => p.ToDto()).ToList();
    }

    /// <summary>Проєкт за ідентифікатором (разом з командою).</summary>
    /// <response code="200">Знайдено.</response>
    /// <response code="404">Проєкту не існує.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ProjectDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var project = await _projects.GetWithTeamAsync(id, ct);
        if (project is null) return NotFoundProblem($"Проєкт з id={id} не знайдено.");
        return project.ToDetailsDto();
    }

    /// <summary>Створення проєкту.</summary>
    /// <response code="201">Створено; заголовок Location містить адресу нового ресурсу.</response>
    /// <response code="400">Помилки валідації (зокрема дата завершення раніше за дату початку).</response>
    [HttpPost]
    [ProducesResponseType<ProjectDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProjectDetailsDto>> Create(ProjectInputDto dto, CancellationToken ct)
    {
        var project = new Project();
        dto.Apply(project);
        await _projects.AddAsync(project, ct);
        await _projects.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = project.Id }, project.ToDetailsDto());
    }

    /// <summary>Зміна проєкту.</summary>
    /// <response code="204">Зміни збережено.</response>
    /// <response code="400">Помилки валідації.</response>
    /// <response code="404">Проєкту не існує.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, ProjectInputDto dto, CancellationToken ct)
    {
        var project = await _projects.FindAsync([id], ct);
        if (project is null) return NotFoundProblem($"Проєкт з id={id} не знайдено.");

        dto.Apply(project);
        await _projects.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Видалення проєкту (разом з призначеннями).</summary>
    /// <response code="204">Видалено.</response>
    /// <response code="404">Проєкту не існує.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var project = await _projects.FindAsync([id], ct);
        if (project is null) return NotFoundProblem($"Проєкт з id={id} не знайдено.");

        _projects.Remove(project);
        await _projects.SaveChangesAsync(ct);
        return NoContent();
    }
}
