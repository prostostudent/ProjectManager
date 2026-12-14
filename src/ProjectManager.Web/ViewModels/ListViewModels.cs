using ProjectManager.Web.Models;

namespace ProjectManager.Web.ViewModels;

/// <summary>Рядок списку співробітників з обчисленою завантаженістю.</summary>
public record EmployeeRow(Employee Employee, int ProjectsCount, int ActiveWorkload);

public class EmployeeIndexViewModel
{
    public List<EmployeeRow> Rows { get; set; } = [];
    public string? Search { get; set; }
    public Department? Department { get; set; }
    public bool? Active { get; set; }
    public string? Sort { get; set; }
}

public class ProjectIndexViewModel
{
    public List<Project> Projects { get; set; } = [];
    public string? Search { get; set; }
    public ProjectStatus? Status { get; set; }
    public ProjectPriority? Priority { get; set; }
    public string? Sort { get; set; }
}

public class AssignmentIndexViewModel
{
    public List<ProjectAssignment> Assignments { get; set; } = [];
    public int? ProjectId { get; set; }
    public int? EmployeeId { get; set; }
}

public class DashboardViewModel
{
    public int EmployeesCount { get; set; }
    public int ActiveEmployeesCount { get; set; }
    public int ProjectsCount { get; set; }
    public int AssignmentsCount { get; set; }
    public decimal TotalBudgetInProgress { get; set; }
    public Dictionary<ProjectStatus, int> ProjectsByStatus { get; set; } = [];
    public List<Project> ActiveProjects { get; set; } = [];
    public List<EmployeeRow> Overloaded { get; set; } = [];
}
