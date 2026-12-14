using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;
using ProjectManager.Web.Infrastructure;
using ProjectManager.Web.Models;
using ProjectManager.Web.Services;
using ProjectManager.Web.ViewModels;

namespace ProjectManager.Web.Controllers;

/// <summary>CRUD-операції над співробітниками.</summary>
[Authorize(Policy = Policies.CanEdit)] // ЛР3: вносити та редагувати дані можуть лише автентифіковані користувачі
public class EmployeesController : Controller
{
    private readonly AppDbContext _context;
    private readonly IFormDraftService _drafts;
    private readonly IProjectChatService _chat;
    private readonly ProjectChatNotifier _chatNotifier;

    public EmployeesController(AppDbContext context, IFormDraftService drafts,
        IProjectChatService chat, ProjectChatNotifier chatNotifier)
    {
        _context = context;
        _drafts = drafts;
        _chat = chat;
        _chatNotifier = chatNotifier;
    }

    // GET: /Employees?search=..&department=..&active=..&sort=..
    [AllowAnonymous]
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
    [AllowAnonymous]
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
    // ЛР2: якщо користувач уже почав заповнювати форму, дані відновлюються з сесії.
    public IActionResult Create()
    {
        var draft = _drafts.Get<Employee>(DraftKeys.EmployeeCreate);
        ViewBag.DraftSavedAt = draft?.SavedAt;
        return View(draft?.Data ?? new Employee());
    }

    // POST: /Employees/Create — запис у БД лише після натискання кнопки «Створити».
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("FirstName,LastName,Email,Phone,Position,Department,HireDate,IsActive")] Employee employee)
    {
        await ValidateUniqueEmailAsync(employee);

        if (!ModelState.IsValid)
        {
            // Невалідні дані не губляться: зберігаємо їх у сесії до виправлення.
            SaveCreateDraft(employee);
            ViewBag.DraftSavedAt = DateTime.Now;
            return View(employee);
        }

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();
        _drafts.Remove(DraftKeys.EmployeeCreate); // очищення сесії після запису

        TempData["Success"] = $"Співробітника «{employee.FullName}» додано.";
        return RedirectToAction(nameof(Details), new { id = employee.Id });
    }

    // GET: /Employees/Edit/5
    // ЛР2: дані, отримані з БД для редагування, зберігаються в сесії; поки користувач не натисне
    // «Записати в БД», усі зміни живуть лише в сесії (і відновлюються після повернення на сторінку).
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var key = DraftKeys.EmployeeEdit(id.Value);
        var draft = _drafts.Get<Employee>(key);
        if (draft is { IsModified: true })
        {
            ViewBag.DraftSavedAt = draft.SavedAt;
            return View(draft.Data);
        }

        var employee = await _context.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (employee is null) return NotFound();

        _drafts.Save(key, employee, $"Редагування: {employee.FullName}", Url.Action(nameof(Edit), new { id })!, isModified: false);
        return View(employee);
    }

    // POST: /Employees/Edit/5 — кнопка «Записати в БД».
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,FirstName,LastName,Email,Phone,Position,Department,HireDate,IsActive")] Employee employee)
    {
        if (id != employee.Id) return NotFound();

        await ValidateUniqueEmailAsync(employee);

        if (!ModelState.IsValid)
        {
            SaveEditDraft(employee);
            ViewBag.DraftSavedAt = DateTime.Now;
            return View(employee);
        }

        var entity = await _context.Employees.FindAsync(id);
        if (entity is null) return NotFound();

        _context.Entry(entity).CurrentValues.SetValues(employee);
        await _context.SaveChangesAsync();
        _drafts.Remove(DraftKeys.EmployeeEdit(id)); // очищення сесії після запису
        await _chatNotifier.RefreshAccessForEmployeeAsync(id); // ЛР4: звільнений співробітник втрачає доступ до чатів

        TempData["Success"] = $"Дані співробітника «{entity.FullName}» записано в БД.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Employees/SaveDraft/5 — збереження введених даних у сесії (кнопка або автозбереження через fetch).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SaveDraft(int? id,
        [Bind("Id,FirstName,LastName,Email,Phone,Position,Department,HireDate,IsActive")] Employee employee)
    {
        if (id is > 0)
        {
            employee.Id = id.Value;
            SaveEditDraft(employee);
        }
        else
        {
            SaveCreateDraft(employee);
        }

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { saved = true, savedAt = DateTime.Now.ToString("HH:mm:ss") });

        TempData["Success"] = "Чернетку збережено в сесії. Дані ще не записано в БД.";
        return id is > 0 ? RedirectToAction(nameof(Edit), new { id }) : RedirectToAction(nameof(Create));
    }

    // POST: /Employees/DiscardDraft/5 — скасування змін (видалення чернетки із сесії).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DiscardDraft(int? id)
    {
        if (id is > 0)
        {
            _drafts.Remove(DraftKeys.EmployeeEdit(id.Value));
            TempData["Success"] = "Незбережені зміни скасовано.";
            return RedirectToAction(nameof(Details), new { id });
        }

        _drafts.Remove(DraftKeys.EmployeeCreate);
        TempData["Success"] = "Чернетку очищено.";
        return RedirectToAction(nameof(Create));
    }

    // GET: /Employees/VerifyEmail — віддалена (Remote) перевірка унікальності email з клієнта.
    [AcceptVerbs("GET", "POST")]
    public async Task<IActionResult> VerifyEmail(string email, int? id)
    {
        if (string.IsNullOrWhiteSpace(email)) return Json(true);

        var normalized = email.Trim();
        var currentId = id ?? 0;
        var exists = await _context.Employees.AnyAsync(e => e.Email == normalized && e.Id != currentId);
        return Json(!exists ? true : "Співробітник з таким email вже існує.");
    }

    private void SaveCreateDraft(Employee employee) =>
        _drafts.Save(DraftKeys.EmployeeCreate, employee, "Новий співробітник", Url.Action(nameof(Create))!, isModified: true);

    private void SaveEditDraft(Employee employee) =>
        _drafts.Save(DraftKeys.EmployeeEdit(employee.Id), employee,
            $"Редагування: {employee.FullName}", Url.Action(nameof(Edit), new { id = employee.Id })!, isModified: true);

    // GET: /Employees/Delete/5
    [Authorize(Policy = Policies.CanDelete)]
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
    [Authorize(Policy = Policies.CanDelete)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var employee = await _context.Employees.FindAsync(id);
        if (employee is not null)
        {
            var userId = await _chat.GetUserIdForEmployeeAsync(id); // ЛР4: обліковий запис до видалення зв'язку
            _context.Employees.Remove(employee); // призначення видаляються каскадно
            await _context.SaveChangesAsync();
            await _chatNotifier.RefreshAccessAsync(userId);
            _drafts.Remove(DraftKeys.EmployeeEdit(id));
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
