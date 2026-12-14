using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;
using ProjectManager.Web.Infrastructure;
using ProjectManager.Web.Models;
using ProjectManager.Web.Services;
using ProjectManager.Web.ViewModels;

namespace ProjectManager.Web.Controllers;

/// <summary>
/// Призначення співробітників до проєктів (CRUD для проміжної сутності зв'язку багато-до-багатьох).
/// Запис ідентифікується парою (employeeId, projectId).
/// </summary>
[Authorize(Policy = Policies.CanEdit)] // ЛР3: вносити та редагувати дані можуть лише автентифіковані користувачі
public class AssignmentsController : Controller
{
    private readonly AppDbContext _context;
    private readonly ProjectChatNotifier _chatNotifier;

    public AssignmentsController(AppDbContext context, ProjectChatNotifier chatNotifier)
    {
        _context = context;
        _chatNotifier = chatNotifier;
    }

    // GET: /Assignments?projectId=..&employeeId=..
    [AllowAnonymous]
    public async Task<IActionResult> Index(int? projectId, int? employeeId)
    {
        var query = _context.ProjectAssignments
            .Include(a => a.Employee)
            .Include(a => a.Project)
            .AsNoTracking();

        if (projectId.HasValue) query = query.Where(a => a.ProjectId == projectId);
        if (employeeId.HasValue) query = query.Where(a => a.EmployeeId == employeeId);

        var list = await query
            .OrderBy(a => a.Project!.Name)
            .ThenBy(a => a.Employee!.LastName)
            .ToListAsync();

        await FillSelectListsAsync(projectId, employeeId, onlyActiveEmployees: false);
        return View(new AssignmentIndexViewModel { Assignments = list, ProjectId = projectId, EmployeeId = employeeId });
    }

    // GET: /Assignments/Create?projectId=1&employeeId=2&returnUrl=...
    public async Task<IActionResult> Create(int? projectId, int? employeeId, string? returnUrl)
    {
        var model = new ProjectAssignment
        {
            ProjectId = projectId ?? 0,
            EmployeeId = employeeId ?? 0
        };
        await FillSelectListsAsync(model.ProjectId, model.EmployeeId);
        ViewBag.ReturnUrl = returnUrl;
        return View(model);
    }

    // POST: /Assignments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EmployeeId,ProjectId,Role,AssignedDate,AllocationPercent")] ProjectAssignment assignment,
        string? returnUrl)
    {
        await ValidateReferencesAsync(assignment, isNew: true);

        if (!ModelState.IsValid)
        {
            await FillSelectListsAsync(assignment.ProjectId, assignment.EmployeeId);
            ViewBag.ReturnUrl = returnUrl;
            return View(assignment);
        }

        _context.ProjectAssignments.Add(assignment);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Співробітника призначено до проєкту.";
        return RedirectToLocal(returnUrl, assignment.ProjectId);
    }

    // GET: /Assignments/Edit?employeeId=1&projectId=2
    public async Task<IActionResult> Edit(int employeeId, int projectId, string? returnUrl)
    {
        var assignment = await FindAsync(employeeId, projectId);
        if (assignment is null) return NotFound();

        ViewBag.ReturnUrl = returnUrl;
        return View(assignment);
    }

    // POST: /Assignments/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        [Bind("EmployeeId,ProjectId,Role,AssignedDate,AllocationPercent")] ProjectAssignment assignment,
        string? returnUrl)
    {
        var entity = await _context.ProjectAssignments.FindAsync(assignment.EmployeeId, assignment.ProjectId);
        if (entity is null) return NotFound();

        if (!ModelState.IsValid)
        {
            assignment.Employee = await _context.Employees.FindAsync(assignment.EmployeeId);
            assignment.Project = await _context.Projects.FindAsync(assignment.ProjectId);
            ViewBag.ReturnUrl = returnUrl;
            return View(assignment);
        }

        entity.Role = assignment.Role;
        entity.AssignedDate = assignment.AssignedDate;
        entity.AllocationPercent = assignment.AllocationPercent;
        await _context.SaveChangesAsync();

        TempData["Success"] = "Призначення оновлено.";
        return RedirectToLocal(returnUrl, assignment.ProjectId);
    }

    // GET: /Assignments/Delete?employeeId=1&projectId=2
    [Authorize(Policy = Policies.CanDelete)]
    public async Task<IActionResult> Delete(int employeeId, int projectId, string? returnUrl)
    {
        var assignment = await FindAsync(employeeId, projectId);
        if (assignment is null) return NotFound();

        ViewBag.ReturnUrl = returnUrl;
        return View(assignment);
    }

    // POST: /Assignments/Delete
    [Authorize(Policy = Policies.CanDelete)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int employeeId, int projectId, string? returnUrl)
    {
        var entity = await _context.ProjectAssignments.FindAsync(employeeId, projectId);
        if (entity is not null)
        {
            _context.ProjectAssignments.Remove(entity);
            await _context.SaveChangesAsync();
            await _chatNotifier.RefreshAccessForEmployeeAsync(employeeId); // ЛР4: закрити чат проєкту, якщо він відкритий
            TempData["Success"] = "Співробітника знято з проєкту.";
        }

        return RedirectToLocal(returnUrl, projectId);
    }

    private Task<ProjectAssignment?> FindAsync(int employeeId, int projectId) =>
        _context.ProjectAssignments
            .Include(a => a.Employee)
            .Include(a => a.Project)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.ProjectId == projectId);

    private async Task ValidateReferencesAsync(ProjectAssignment a, bool isNew)
    {
        // Атрибути [Range] уже перевірили, що щось обрано; тут перевіряємо, що запис справді існує в БД.
        if (a.EmployeeId > 0 && !await _context.Employees.AnyAsync(e => e.Id == a.EmployeeId))
            ModelState.AddModelError(nameof(a.EmployeeId), "Обраного співробітника не існує.");
        if (a.ProjectId > 0 && !await _context.Projects.AnyAsync(p => p.Id == a.ProjectId))
            ModelState.AddModelError(nameof(a.ProjectId), "Обраного проєкту не існує.");

        if (isNew && await _context.ProjectAssignments.AnyAsync(x => x.EmployeeId == a.EmployeeId && x.ProjectId == a.ProjectId))
            ModelState.AddModelError(string.Empty, "Цього співробітника вже призначено до обраного проєкту.");
    }

    private async Task FillSelectListsAsync(int? projectId, int? employeeId, bool onlyActiveEmployees = true)
    {
        var employees = await _context.Employees
            .Where(e => !onlyActiveEmployees || e.IsActive)
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .AsNoTracking()
            .ToListAsync();
        var projects = await _context.Projects
            .OrderBy(p => p.Name)
            .AsNoTracking()
            .ToListAsync();

        ViewBag.Employees = new SelectList(
            employees.Select(e => new { e.Id, Name = $"{e.FullName} — {e.Position}" }), "Id", "Name", employeeId);
        ViewBag.Projects = new SelectList(projects, nameof(Project.Id), nameof(Project.Name), projectId);
    }

    private IActionResult RedirectToLocal(string? returnUrl, int projectId)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction("Details", "Projects", new { id = projectId });
    }
}
