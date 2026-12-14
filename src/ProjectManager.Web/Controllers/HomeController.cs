using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;
using ProjectManager.Web.Models;
using ProjectManager.Web.ViewModels;

namespace ProjectManager.Web.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _context;

    public HomeController(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Головна сторінка — зведена інформація (дашборд).</summary>
    public async Task<IActionResult> Index()
    {
        var projects = await _context.Projects
            .Include(p => p.Assignments)
            .AsNoTracking()
            .ToListAsync();

        var employees = await _context.Employees
            .Include(e => e.Assignments).ThenInclude(a => a.Project)
            .AsNoTracking()
            .ToListAsync();

        var model = new DashboardViewModel
        {
            EmployeesCount = employees.Count,
            ActiveEmployeesCount = employees.Count(e => e.IsActive),
            ProjectsCount = projects.Count,
            AssignmentsCount = projects.Sum(p => p.Assignments.Count),
            TotalBudgetInProgress = projects.Where(p => p.Status == ProjectStatus.InProgress).Sum(p => p.Budget),
            ProjectsByStatus = Enum.GetValues<ProjectStatus>()
                .ToDictionary(s => s, s => projects.Count(p => p.Status == s)),
            ActiveProjects = projects
                .Where(p => p.Status == ProjectStatus.InProgress)
                .OrderBy(p => p.EndDate ?? DateTime.MaxValue)
                .ToList(),
            Overloaded = employees
                .Select(e => new EmployeeRow(e, e.Assignments.Count,
                    e.Assignments.Where(a => a.Project!.Status == ProjectStatus.InProgress).Sum(a => a.AllocationPercent)))
                .Where(r => r.ActiveWorkload > 100)
                .OrderByDescending(r => r.ActiveWorkload)
                .ToList()
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
