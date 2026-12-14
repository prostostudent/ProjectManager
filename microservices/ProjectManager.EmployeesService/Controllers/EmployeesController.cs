using Microsoft.AspNetCore.Mvc;
using ProjectManager.BuildingBlocks;
using ProjectManager.EmployeesService.Clients;
using ProjectManager.EmployeesService.Dtos;
using ProjectManager.EmployeesService.Models;
using ProjectManager.EmployeesService.Repositories;

namespace ProjectManager.EmployeesService.Controllers;

/// <summary>CRUD-операції над співробітниками.</summary>
[Route("api/employees")]
[Tags("Співробітники")]
public class EmployeesController(IEmployeeRepository employees, AssignmentsClient assignments) : ApiControllerBase
{
    /// <summary>Список співробітників.</summary>
    /// <param name="search">Пошук за ім'ям, прізвищем, email або посадою.</param>
    /// <param name="department">Фільтр за відділом.</param>
    /// <param name="isActive">true — лише працюючі.</param>
    /// <param name="ids">Вибірка за ідентифікаторами (використовують інші сервіси): ?ids=1&amp;ids=2.</param>
    /// <param name="ct">Скасування запиту.</param>
    [HttpGet]
    [ProducesResponseType<List<EmployeeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<EmployeeDto>>> GetAll([FromQuery] string? search, [FromQuery] Department? department,
        [FromQuery] bool? isActive, [FromQuery] int[]? ids, CancellationToken ct)
    {
        var list = await employees.SearchAsync(new EmployeeFilter(search, department, isActive, ids), ct);
        return list.Select(EmployeeDto.From).ToList();
    }

    /// <summary>Співробітник за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmployeeDto>> GetById(int id, CancellationToken ct)
    {
        var employee = await employees.GetAsync(id, ct);
        if (employee is null) return NotFoundProblem($"Співробітника з id={id} не знайдено.");
        return EmployeeDto.From(employee);
    }

    /// <summary>Створення співробітника.</summary>
    /// <response code="201">Створено.</response>
    /// <response code="400">Помилки валідації.</response>
    /// <response code="409">Email уже зайнятий.</response>
    [HttpPost]
    [ProducesResponseType<EmployeeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmployeeDto>> Create(EmployeeInputDto dto, CancellationToken ct)
    {
        if (await employees.EmailExistsAsync(dto.Email, null, ct))
            return ConflictProblem($"Співробітник з email {dto.Email.Trim()} уже існує.");

        var employee = new Employee();
        dto.ApplyTo(employee);
        await employees.AddAsync(employee, ct);
        await employees.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, EmployeeDto.From(employee));
    }

    /// <summary>Зміна даних співробітника.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, EmployeeInputDto dto, CancellationToken ct)
    {
        var employee = await employees.FindAsync([id], ct);
        if (employee is null) return NotFoundProblem($"Співробітника з id={id} не знайдено.");
        if (await employees.EmailExistsAsync(dto.Email, id, ct))
            return ConflictProblem($"Співробітник з email {dto.Email.Trim()} уже існує.");

        dto.ApplyTo(employee);
        await employees.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Видалення співробітника; сервіс призначень отримує запит на видалення його призначень.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var employee = await employees.FindAsync([id], ct);
        if (employee is null) return NotFoundProblem($"Співробітника з id={id} не знайдено.");

        employees.Remove(employee);
        await employees.SaveChangesAsync(ct);
        await assignments.RemoveEmployeeAssignmentsAsync(id, ct); // міжсервісна взаємодія (HTTP)
        return NoContent();
    }
}
