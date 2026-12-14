using System.ComponentModel.DataAnnotations;

namespace ProjectManager.Web.Models;

/// <summary>Проєкт, над яким працюють співробітники.</summary>
public class Project
{
    public int Id { get; set; }

    [Display(Name = "Назва")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Опис")]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    [Display(Name = "Дата початку")]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Display(Name = "Дата завершення")]
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }

    [Display(Name = "Статус")]
    public ProjectStatus Status { get; set; } = ProjectStatus.Planned;

    [Display(Name = "Пріоритет")]
    public ProjectPriority Priority { get; set; } = ProjectPriority.Medium;

    [Display(Name = "Бюджет, грн")]
    [DataType(DataType.Currency)]
    public decimal Budget { get; set; }

    /// <summary>Команда проєкту (зв'язок багато-до-багатьох через ProjectAssignment).</summary>
    public ICollection<ProjectAssignment> Assignments { get; set; } = new List<ProjectAssignment>();
}
