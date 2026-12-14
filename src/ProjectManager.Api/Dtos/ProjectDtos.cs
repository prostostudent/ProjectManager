using System.ComponentModel.DataAnnotations;
using ProjectManager.Api.Models;

namespace ProjectManager.Api.Dtos;

/// <summary>Проєкт у списку.</summary>
public class ProjectDto
{
    /// <example>1</example>
    public int Id { get; set; }
    /// <example>CRM для відділу продажів</example>
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public ProjectStatus Status { get; set; }
    public ProjectPriority Priority { get; set; }
    /// <example>850000</example>
    public decimal Budget { get; set; }
    /// <summary>Кількість учасників.</summary>
    public int TeamSize { get; set; }
}

/// <summary>Проєкт з командою.</summary>
public class ProjectDetailsDto : ProjectDto
{
    public List<AssignmentDto> Team { get; set; } = [];
}

/// <summary>Дані для створення або зміни проєкту.</summary>
public class ProjectInputDto : IValidatableObject
{
    /// <example>Чат-бот підтримки</example>
    [Required(ErrorMessage = "Вкажіть назву проєкту.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Назва має містити від {2} до {1} символів.")]
    public string Name { get; set; } = string.Empty;

    /// <example>Бот для відповідей на типові запитання клієнтів.</example>
    [StringLength(1000, ErrorMessage = "Опис не може бути довшим за {1} символів.")]
    public string? Description { get; set; }

    /// <example>2026-12-01</example>
    [Required(ErrorMessage = "Вкажіть дату початку.")]
    public DateTime? StartDate { get; set; }

    /// <example>2027-06-30</example>
    public DateTime? EndDate { get; set; }

    /// <example>Planned</example>
    [Required(ErrorMessage = "Оберіть статус.")]
    public ProjectStatus? Status { get; set; }

    /// <example>Medium</example>
    [Required(ErrorMessage = "Оберіть пріоритет.")]
    public ProjectPriority? Priority { get; set; }

    /// <example>250000</example>
    [Required(ErrorMessage = "Вкажіть бюджет.")]
    [Range(typeof(decimal), "0", "1000000000", ErrorMessage = "Бюджет має бути в межах від {1} до {2}.")]
    public decimal? Budget { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate.HasValue && EndDate.HasValue && EndDate.Value.Date < StartDate.Value.Date)
            yield return new ValidationResult("Дата завершення не може бути раніше за дату початку.", [nameof(EndDate)]);
        if (Status == ProjectStatus.Completed && !EndDate.HasValue)
            yield return new ValidationResult("Для завершеного проєкту потрібно вказати дату завершення.", [nameof(EndDate)]);
        if (Status.HasValue && !Enum.IsDefined(Status.Value))
            yield return new ValidationResult("Невідомий статус.", [nameof(Status)]);
        if (Priority.HasValue && !Enum.IsDefined(Priority.Value))
            yield return new ValidationResult("Невідомий пріоритет.", [nameof(Priority)]);
    }
}
