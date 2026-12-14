using System.Security.Claims;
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

/// <summary>CRUD-операції над проєктами та перегляд команди проєкту.</summary>
[Authorize(Policy = Policies.CanEdit)] // ЛР3: вносити та редагувати дані можуть лише автентифіковані користувачі
public class ProjectsController : Controller
{
    private readonly AppDbContext _context;
    private readonly IFormDraftService _drafts;
    private readonly IProjectChatService _chat;
    private readonly ChatFileStorage _chatFiles;

    public ProjectsController(AppDbContext context, IFormDraftService drafts, IProjectChatService chat, ChatFileStorage chatFiles)
    {
        _context = context;
        _drafts = drafts;
        _chat = chat;
        _chatFiles = chatFiles;
    }

    // GET: /Projects?search=..&status=..&priority=..&sort=..
    [AllowAnonymous]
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
    [AllowAnonymous]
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

        // ЛР4: кнопка «Чат проєкту» лише для учасників проєкту.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        ViewBag.IsChatMember = userId is not null && await _chat.IsMemberAsync(project.Id, userId);

        return View(project);
    }

    // GET: /Projects/Create — ЛР2: відновлення введених раніше даних із сесії.
    public IActionResult Create()
    {
        var draft = _drafts.Get<Project>(DraftKeys.ProjectCreate);
        ViewBag.DraftSavedAt = draft?.SavedAt;
        return View(draft?.Data ?? new Project());
    }

    // POST: /Projects/Create — запис у БД лише після натискання кнопки «Створити».
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,StartDate,EndDate,Status,Priority,Budget")] Project project)
    {
        if (!ModelState.IsValid)
        {
            SaveCreateDraft(project);
            ViewBag.DraftSavedAt = DateTime.Now;
            return View(project);
        }

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();
        _drafts.Remove(DraftKeys.ProjectCreate); // очищення сесії після запису

        TempData["Success"] = $"Проєкт «{project.Name}» створено.";
        return RedirectToAction(nameof(Details), new { id = project.Id });
    }

    // GET: /Projects/Edit/5 — дані з БД кладуться в сесію; змінена чернетка має пріоритет над БД.
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var key = DraftKeys.ProjectEdit(id.Value);
        var draft = _drafts.Get<Project>(key);
        if (draft is { IsModified: true })
        {
            ViewBag.DraftSavedAt = draft.SavedAt;
            return View(draft.Data);
        }

        var project = await _context.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (project is null) return NotFound();

        _drafts.Save(key, project, $"Редагування: {project.Name}", Url.Action(nameof(Edit), new { id })!, isModified: false);
        return View(project);
    }

    // POST: /Projects/Edit/5 — кнопка «Записати в БД».
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,Description,StartDate,EndDate,Status,Priority,Budget")] Project project)
    {
        if (id != project.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            SaveEditDraft(project);
            ViewBag.DraftSavedAt = DateTime.Now;
            return View(project);
        }

        var entity = await _context.Projects.FindAsync(id);
        if (entity is null) return NotFound();

        _context.Entry(entity).CurrentValues.SetValues(project);
        await _context.SaveChangesAsync();
        _drafts.Remove(DraftKeys.ProjectEdit(id)); // очищення сесії після запису

        TempData["Success"] = $"Проєкт «{entity.Name}» записано в БД.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Projects/SaveDraft/5 — збереження введених даних у сесії (кнопка або автозбереження).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SaveDraft(int? id,
        [Bind("Id,Name,Description,StartDate,EndDate,Status,Priority,Budget")] Project project)
    {
        if (id is > 0)
        {
            project.Id = id.Value;
            SaveEditDraft(project);
        }
        else
        {
            SaveCreateDraft(project);
        }

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { saved = true, savedAt = DateTime.Now.ToString("HH:mm:ss") });

        TempData["Success"] = "Чернетку збережено в сесії. Дані ще не записано в БД.";
        return id is > 0 ? RedirectToAction(nameof(Edit), new { id }) : RedirectToAction(nameof(Create));
    }

    // POST: /Projects/DiscardDraft/5 — скасування змін.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DiscardDraft(int? id)
    {
        if (id is > 0)
        {
            _drafts.Remove(DraftKeys.ProjectEdit(id.Value));
            TempData["Success"] = "Незбережені зміни скасовано.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _drafts.Remove(DraftKeys.ProjectCreate);
        TempData["Success"] = "Чернетку очищено.";
        return RedirectToAction(nameof(Create));
    }

    private void SaveCreateDraft(Project project) =>
        _drafts.Save(DraftKeys.ProjectCreate, project, "Новий проєкт", Url.Action(nameof(Create))!, isModified: true);

    private void SaveEditDraft(Project project) =>
        _drafts.Save(DraftKeys.ProjectEdit(project.Id), project,
            $"Редагування: {project.Name}", Url.Action(nameof(Edit), new { id = project.Id })!, isModified: true);

    // GET: /Projects/Delete/5
    [Authorize(Policy = Policies.CanDelete)]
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
    [Authorize(Policy = Policies.CanDelete)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project is not null)
        {
            _context.Projects.Remove(project); // призначення та повідомлення чату видаляються каскадно
            await _context.SaveChangesAsync();
            _chatFiles.DeleteProjectFiles(id); // ЛР4: вкладення чату на диску
            _drafts.Remove(DraftKeys.ProjectEdit(id));
            TempData["Success"] = $"Проєкт «{project.Name}» видалено.";
        }

        return RedirectToAction(nameof(Index));
    }
}
