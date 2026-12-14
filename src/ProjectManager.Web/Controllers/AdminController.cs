using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Infrastructure;
using ProjectManager.Web.Models;
using ProjectManager.Web.ViewModels;

namespace ProjectManager.Web.Controllers;

/// <summary>
/// Адмін-панель: керування зареєстрованими користувачами та ролями.
/// Доступ лише для користувачів з роллю «Admin».
/// </summary>
[Authorize(Policy = Policies.AdminOnly)]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AdminController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // GET: /Admin?search=..&role=..
    public async Task<IActionResult> Index(string? search, string? role)
    {
        var users = await _userManager.Users.OrderBy(u => u.FullName).AsNoTracking().ToListAsync();
        var currentId = _userManager.GetUserId(User);

        var rows = new List<AdminUserRow>();
        foreach (var u in users)
        {
            rows.Add(new AdminUserRow
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                Roles = await _userManager.GetRolesAsync(u),
                RegisteredAt = u.RegisteredAt,
                IsLockedOut = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow,
                IsCurrentUser = u.Id == currentId
            });
        }

        var model = new AdminUsersViewModel
        {
            TotalUsers = rows.Count,
            LockedUsers = rows.Count(r => r.IsLockedOut),
            RoleCounts = (await _roleManager.Roles.Select(r => r.Name!).ToListAsync())
                .ToDictionary(r => r, r => rows.Count(x => x.Roles.Contains(r))),
            Search = search,
            Role = role
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            rows = rows.Where(r => r.FullName.ContainsCi(term) || r.Email.ContainsCi(term)).ToList();
        }
        if (!string.IsNullOrEmpty(role))
            rows = rows.Where(r => r.Roles.Contains(role)).ToList();

        model.Users = rows;
        return View(model);
    }

    // GET: /Admin/Create
    public async Task<IActionResult> Create()
    {
        await FillRolesAsync();
        return View(new AdminCreateUserViewModel { SelectedRoles = [AppRoles.User] });
    }

    // POST: /Admin/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminCreateUserViewModel model)
    {
        if (ModelState.IsValid)
        {
            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                EmailConfirmed = true,
                FullName = model.FullName.Trim()
            };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                var roles = await ValidRolesAsync(model.SelectedRoles);
                if (roles.Count > 0) await _userManager.AddToRolesAsync(user, roles);

                TempData["Success"] = $"Користувача {user.Email} створено.";
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }

        await FillRolesAsync();
        return View(model);
    }

    // GET: /Admin/Edit/{id}
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        await FillRolesAsync();
        return View(new AdminEditUserViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            SelectedRoles = (await _userManager.GetRolesAsync(user)).ToList()
        });
    }

    // POST: /Admin/Edit/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AdminEditUserViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null) return NotFound();

        var currentRoles = await _userManager.GetRolesAsync(user);
        var newRoles = await ValidRolesAsync(model.SelectedRoles);

        // Захист: адміністратор не може зняти роль Admin сам із себе, і в системі має лишатися хоча б один адміністратор.
        if (currentRoles.Contains(AppRoles.Admin) && !newRoles.Contains(AppRoles.Admin))
        {
            if (user.Id == _userManager.GetUserId(User))
                ModelState.AddModelError(string.Empty, "Не можна зняти роль адміністратора із власного облікового запису.");
            else if ((await _userManager.GetUsersInRoleAsync(AppRoles.Admin)).Count <= 1)
                ModelState.AddModelError(string.Empty, "У системі має залишитися хоча б один адміністратор.");
        }

        if (ModelState.IsValid)
        {
            user.FullName = model.FullName.Trim();
            var email = model.Email.Trim();
            if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                user.Email = email;
                user.UserName = email;
            }

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles.Except(newRoles));
                await _userManager.AddToRolesAsync(user, newRoles.Except(currentRoles));

                TempData["Success"] = $"Дані користувача {user.Email} оновлено.";
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }

        await FillRolesAsync();
        return View(model);
    }

    // GET: /Admin/ResetPassword/{id}
    public async Task<IActionResult> ResetPassword(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        return View(new AdminResetPasswordViewModel { Id = user.Id, Email = user.Email ?? string.Empty });
    }

    // POST: /Admin/ResetPassword/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(AdminResetPasswordViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null) return NotFound();

        if (ModelState.IsValid)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
            if (result.Succeeded)
            {
                TempData["Success"] = $"Пароль користувача {user.Email} змінено.";
                return RedirectToAction(nameof(Index));
            }
            AddErrors(result);
        }

        model.Email = user.Email ?? string.Empty;
        return View(model);
    }

    // POST: /Admin/ToggleLock/{id} — блокування / розблокування облікового запису.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "Не можна заблокувати власний обліковий запис.";
            return RedirectToAction(nameof(Index));
        }

        var locked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;
        await _userManager.SetLockoutEnabledAsync(user, true);
        await _userManager.SetLockoutEndDateAsync(user, locked ? null : DateTimeOffset.MaxValue);
        if (!locked)
            await _userManager.UpdateSecurityStampAsync(user); // завершити активні сеанси користувача

        TempData["Success"] = locked ? $"Користувача {user.Email} розблоковано." : $"Користувача {user.Email} заблоковано.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Delete/{id}
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        ViewBag.Roles = await _userManager.GetRolesAsync(user);
        return View(user);
    }

    // POST: /Admin/Delete/{id}
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "Не можна видалити власний обліковий запис.";
            return RedirectToAction(nameof(Index));
        }

        if (await _userManager.IsInRoleAsync(user, AppRoles.Admin) &&
            (await _userManager.GetUsersInRoleAsync(AppRoles.Admin)).Count <= 1)
        {
            TempData["Error"] = "Не можна видалити останнього адміністратора.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _userManager.DeleteAsync(user);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? $"Користувача {user.Email} видалено."
            : string.Join(" ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Roles
    public async Task<IActionResult> Roles()
    {
        var roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        var rows = new List<AdminRoleRow>();
        foreach (var r in roles)
        {
            var count = (await _userManager.GetUsersInRoleAsync(r.Name!)).Count;
            rows.Add(new AdminRoleRow(r.Name!, count, AppRoles.All.Contains(r.Name)));
        }
        return View(rows);
    }

    // POST: /Admin/CreateRole
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRole(string name)
    {
        name = name?.Trim() ?? string.Empty;
        if (name.Length is < 2 or > 50)
        {
            TempData["Error"] = "Назва ролі має містити від 2 до 50 символів.";
        }
        else
        {
            var result = await _roleManager.CreateAsync(new IdentityRole(name));
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"Роль «{name}» створено."
                : string.Join(" ", result.Errors.Select(e => e.Description));
        }
        return RedirectToAction(nameof(Roles));
    }

    // POST: /Admin/DeleteRole
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRole(string name)
    {
        if (AppRoles.All.Contains(name))
        {
            TempData["Error"] = "Системні ролі видаляти не можна.";
            return RedirectToAction(nameof(Roles));
        }

        var role = await _roleManager.FindByNameAsync(name);
        if (role is not null)
        {
            await _roleManager.DeleteAsync(role);
            TempData["Success"] = $"Роль «{name}» видалено.";
        }
        return RedirectToAction(nameof(Roles));
    }

    private async Task FillRolesAsync() =>
        ViewBag.AllRoles = await _roleManager.Roles.OrderBy(r => r.Name).Select(r => r.Name!).ToListAsync();

    private async Task<List<string>> ValidRolesAsync(IEnumerable<string>? selected)
    {
        var all = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
        return (selected ?? []).Where(all.Contains).Distinct().ToList();
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
