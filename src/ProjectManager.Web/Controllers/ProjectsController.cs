using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;
using ProjectManager.Web.Infrastructure;
using ProjectManager.Web.Models;
using ProjectManager.Web.ViewModels;

namespace ProjectManager.Web.Controllers;

/// <summary>CRUD-операції над проєктами та перегляд команди проєкту.</summary>
public class ProjectsController : Controller
{
    private readonly AppDbContext _context;

    public ProjectsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /Projects?search=..&status=..&priority=..&sort=..
    public async Task<IActionResult> Index(string? search, ProjectStatus? status, ProjectPriority? priority, string? sort)
    {
        var query = _context.Projects
            .Include(p => p.Assignments)
            .AsNoTracking();

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);
        if (priority.HasValue)
            query = query.Where(p => p.Priority == priority.Value);

        query = sort switch
        {
            "name" => query.OrderBy(p => p.Name),
            "name_desc" => query.OrderByDescending(p => p.Name),
            "start" => query.OrderBy(p => p.StartDate),
            "budget" => query.OrderBy(p => p.Budget),
            "budget_desc" => query.OrderByDescending(p => p.Budget),
            _ => query.OrderByDescending(p => p.StartDate)
        };

        var projects = await query.ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            projects = projects.Where(p => p.Name.ContainsCi(term) || p.Description.ContainsCi(term)).ToList();
        }

        return View(new ProjectIndexViewModel
        {
            Projects = projects,
            Search = search,
            Status = status,
            Priority = priority,
            Sort = sort
        });
    }

    // GET: /Projects/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();

        var project = await _context.Projects
            .Include(p => p.Assignments).ThenInclude(a => a.Employee)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project is null) return NotFound();

        // Співробітники, яких ще можна призначити до проєкту (для швидкої форми на сторінці).
        var assignedIds = project.Assignments.Select(a => a.EmployeeId).ToList();
        var available = await _context.Employees
            .Where(e => e.IsActive && !assignedIds.Contains(e.Id))
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .AsNoTracking()
            .ToListAsync();
        ViewBag.AvailableEmployees = new SelectList(
            available.Select(e => new { e.Id, Name = $"{e.FullName} — {e.Position}" }), "Id", "Name");

        return View(project);
    }

    // GET: /Projects/Create
    public IActionResult Create()
    {
        return View(new Project());
    }

    // POST: /Projects/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,StartDate,EndDate,Status,Priority,Budget")] Project project)
    {
        if (!ModelState.IsValid)
            return View(project);

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Проєкт «{project.Name}» створено.";
        return RedirectToAction(nameof(Details), new { id = project.Id });
    }

    // GET: /Projects/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var project = await _context.Projects.FindAsync(id);
        return project is null ? NotFound() : View(project);
    }

    // POST: /Projects/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,Description,StartDate,EndDate,Status,Priority,Budget")] Project project)
    {
        if (id != project.Id) return NotFound();

        if (!ModelState.IsValid)
            return View(project);

        var entity = await _context.Projects.FindAsync(id);
        if (entity is null) return NotFound();

        _context.Entry(entity).CurrentValues.SetValues(project);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Проєкт «{entity.Name}» оновлено.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Projects/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();

        var project = await _context.Projects
            .Include(p => p.Assignments).ThenInclude(a => a.Employee)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        return project is null ? NotFound() : View(project);
    }

    // POST: /Projects/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project is not null)
        {
            _context.Projects.Remove(project); // призначення видаляються каскадно
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Проєкт «{project.Name}» видалено.";
        }

        return RedirectToAction(nameof(Index));
    }
}
