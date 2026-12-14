using Microsoft.AspNetCore.Mvc;
using ProjectManager.Api.Dtos;
using ProjectManager.Api.Models;
using ProjectManager.Api.Repositories;

namespace ProjectManager.Api.Controllers;

/// <summary>CRUD-операції над співробітниками.</summary>
[Route("api/employees")]
[Tags("Співробітники")]
public class EmployeesController : ApiControllerBase
{
    private readonly IEmployeeRepository _employees;

    public EmployeesController(IEmployeeRepository employees)
    {
        _employees = employees;
    }

    /// <summary>Список співробітників.</summary>
    /// <param name="search">Пошук за ім'ям, прізвищем, email або посадою (без урахування регістру).</param>
    /// <param name="department">Фільтр за відділом.</param>
    /// <param name="isActive">true — лише працюючі, false — звільнені.</param>
    /// <param name="ct">Скасування запиту.</param>
    [HttpGet]
    [ProducesResponseType<List<EmployeeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EmployeeDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] Department? department, [FromQuery] bool? isActive, CancellationToken ct)
    {
        var employees = await _employees.SearchAsync(new EmployeeFilter(search, department, isActive), ct);
        return employees.Select(e => e.ToDto()).ToList();
    }

    /// <summary>Співробітник за ідентифікатором (разом з його проєктами).</summary>
    /// <response code="200">Знайдено.</response>
    /// <response code="404">Співробітника не існує.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType<EmployeeDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var employee = await _employees.GetWithProjectsAsync(id, ct);
        if (employee is null) return NotFoundProblem($"Співробітника з id={id} не знайдено.");
        return employee.ToDetailsDto();
    }

    /// <summary>Проєкти, у яких бере участь співробітник.</summary>
    [HttpGet("{id:int}/projects")]
    [ProducesResponseType<List<EmployeeProjectDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<EmployeeProjectDto>>> GetProjects(int id, CancellationToken ct)
    {
        var employee = await _employees.GetWithProjectsAsync(id, ct);
        if (employee is null) return NotFoundProblem($"Співробітника з id={id} не знайдено.");
        return employee.ToDetailsDto().Projects;
    }

    /// <summary>Створення співробітника.</summary>
    /// <response code="201">Створено; заголовок Location містить адресу нового ресурсу.</response>
    /// <response code="400">Помилки валідації.</response>
    /// <response code="409">Співробітник з таким email уже існує.</response>
    [HttpPost]
    [ProducesResponseType<EmployeeDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeDetailsDto>> Create(EmployeeInputDto dto, CancellationToken ct)
    {
        if (await _employees.EmailExistsAsync(dto.Email, null, ct))
            return ConflictProblem($"Співробітник з email {dto.Email.Trim()} уже існує.");

        var employee = new Employee();
        dto.Apply(employee);
        await _employees.AddAsync(employee, ct);
        await _employees.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, employee.ToDetailsDto());
    }

    /// <summary>Зміна даних співробітника.</summary>
    /// <response code="204">Зміни збережено.</response>
    /// <response code="400">Помилки валідації.</response>
    /// <response code="404">Співробітника не існує.</response>
    /// <response code="409">Email зайнятий іншим співробітником.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, EmployeeInputDto dto, CancellationToken ct)
    {
        var employee = await _employees.FindAsync([id], ct);
        if (employee is null) return NotFoundProblem($"Співробітника з id={id} не знайдено.");

        if (await _employees.EmailExistsAsync(dto.Email, id, ct))
            return ConflictProblem($"Співробітник з email {dto.Email.Trim()} уже існує.");

        dto.Apply(employee);
        await _employees.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Видалення співробітника (разом з його призначеннями).</summary>
    /// <response code="204">Видалено.</response>
    /// <response code="404">Співробітника не існує.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var employee = await _employees.FindAsync([id], ct);
        if (employee is null) return NotFoundProblem($"Співробітника з id={id} не знайдено.");

        _employees.Remove(employee);
        await _employees.SaveChangesAsync(ct);
        return NoContent();
    }
}
