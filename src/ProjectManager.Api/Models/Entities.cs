namespace ProjectManager.Api.Models;

/// <summary>Відділ компанії.</summary>
public enum Department
{
    Development,
    QualityAssurance,
    Design,
    Analytics,
    DevOps,
    Management
}

/// <summary>Статус проєкту.</summary>
public enum ProjectStatus
{
    Planned,
    InProgress,
    OnHold,
    Completed,
    Cancelled
}

/// <summary>Пріоритет проєкту.</summary>
public enum ProjectPriority
{
    Low,
    Medium,
    High,
    Critical
}

/// <summary>Співробітник (сутність БД).</summary>
public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Position { get; set; } = string.Empty;
    public Department Department { get; set; }
    public DateTime HireDate { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ProjectAssignment> Assignments { get; set; } = new List<ProjectAssignment>();
}

/// <summary>Проєкт (сутність БД).</summary>
public class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public ProjectStatus Status { get; set; }
    public ProjectPriority Priority { get; set; }
    public decimal Budget { get; set; }

    public ICollection<ProjectAssignment> Assignments { get; set; } = new List<ProjectAssignment>();
}

/// <summary>Призначення співробітника до проєкту — проміжна сутність зв'язку багато-до-багатьох.</summary>
public class ProjectAssignment
{
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public string Role { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; }
    public int AllocationPercent { get; set; }
}
