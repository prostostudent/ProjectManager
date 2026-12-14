namespace ProjectManager.ProjectsService.Models;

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

/// <summary>Проєкт. Сервіс проєктів — єдиний власник цих даних.</summary>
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
}
