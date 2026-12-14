using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;
using ProjectManager.Web.Infrastructure;
using ProjectManager.Web.Models;
using ProjectManager.Web.ViewModels;

namespace ProjectManager.Web.Controllers;

/// <summary>CRUD-операції над співробітниками.</summary>
public class EmployeesController : Controller
{
    private readonly AppDbContext _context;

    public EmployeesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /Employees?search=..&department=..&active=..&sort=..
    public async Task<IActionResult> Index(string? search, Department? department, bool? active, string? sort)
    {
        var query = _context.Employees
            .Include(e => e.Assignments).ThenInclude(a => a.Project)
            .AsNoTracking();

        if (department.HasValue)
            query = query.Where(e => e.Department == department.Value);
        if (active.HasValue)
            query = query.Where(e => e.IsActive == active.Value);

        var employees = await query.ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            employees = employees.Where(e =>
                    e.FirstName.ContainsCi(term) || e.LastName.ContainsCi(term) ||
                    e.Email.ContainsCi(term) || e.Position.ContainsCi(term))
                .ToList();
        }

        var rows = employees.Select(e => new EmployeeRow(
                e,
                e.Assignments.Count,
                e.Assignments.Where(a => a.Project!.Status == ProjectStatus.InProgress).Sum(a => a.AllocationPercent)))
            .ToList();

        rows = sort switch
        {
            "name_desc" => rows.OrderByDescending(r => r.Employee.LastName).ThenByDescending(r => r.Employee.FirstName).ToList(),
            "hire" => rows.OrderBy(r => r.Employee.HireDate).ToList(),
            "hire_desc" => rows.OrderByDescending(r => r.Employee.HireDate).ToList(),
            "load" => rows.OrderBy(r => r.ActiveWorkload).ToList(),
            "load_desc" => rows.OrderByDescending(r => r.ActiveWorkload).ToList(),
            _ => rows.OrderBy(r => r.Employee.LastName).ThenBy(r => r.Employee.FirstName).ToList()
        };

        return View(new EmployeeIndexViewModel
        {
            Rows = rows,
            Search = search,
            Department = department,
            Active = active,
            Sort = sort
        });
    }

    // GET: /Employees/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();

        var employee = await _context.Employees
            .Include(e => e.Assignments).ThenInclude(a => a.Project)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        return employee is null ? NotFound() : View(employee);
    }

    // GET: /Employees/Create
    public IActionResult Create()
    {
        return View(new Employee());
    }

    // POST: /Employees/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("FirstName,LastName,Email,Phone,Position,Department,HireDate,IsActive")] Employee employee)
    {
        await ValidateUniqueEmailAsync(employee);

        if (!ModelState.IsValid)
            return View(employee);

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Співробітника «{employee.FullName}» додано.";
        return RedirectToAction(nameof(Details), new { id = employee.Id });
    }

    // GET: /Employees/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var employee = await _context.Employees.FindAsync(id);
        return employee is null ? NotFound() : View(employee);
    }

    // POST: /Employees/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,FirstName,LastName,Email,Phone,Position,Department,HireDate,IsActive")] Employee employee)
    {
        if (id != employee.Id) return NotFound();

        await ValidateUniqueEmailAsync(employee);

        if (!ModelState.IsValid)
            return View(employee);

        var entity = await _context.Employees.FindAsync(id);
        if (entity is null) return NotFound();

        _context.Entry(entity).CurrentValues.SetValues(employee);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Дані співробітника «{entity.FullName}» оновлено.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Employees/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();

        var employee = await _context.Employees
            .Include(e => e.Assignments).ThenInclude(a => a.Project)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        return employee is null ? NotFound() : View(employee);
    }

    // POST: /Employees/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var employee = await _context.Employees.FindAsync(id);
        if (employee is not null)
        {
            _context.Employees.Remove(employee); // призначення видаляються каскадно
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Співробітника «{employee.FullName}» видалено.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Email співробітника має бути унікальним.</summary>
    private async Task ValidateUniqueEmailAsync(Employee employee)
    {
        if (string.IsNullOrWhiteSpace(employee.Email)) return;

        var email = employee.Email.Trim();
        var exists = await _context.Employees.AnyAsync(e => e.Email == email && e.Id != employee.Id);
        if (exists)
            ModelState.AddModelError(nameof(Employee.Email), "Співробітник з таким email вже існує.");
    }
}
