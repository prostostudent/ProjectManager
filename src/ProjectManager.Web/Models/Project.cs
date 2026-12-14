using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ProjectManager.Web.Validation;

namespace ProjectManager.Web.Models;

/// <summary>Проєкт, над яким працюють співробітники.</summary>
public class Project : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Назва")]
    [Required(ErrorMessage = "Вкажіть назву проєкту.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Назва має містити від {2} до {1} символів.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Опис")]
    [DataType(DataType.MultilineText)]
    [StringLength(1000, ErrorMessage = "Опис не може бути довшим за {1} символів.")]
    public string? Description { get; set; }

    [Display(Name = "Дата початку")]
    [DataType(DataType.Date)]
    [Required(ErrorMessage = "Вкажіть дату початку.")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Display(Name = "Дата завершення")]
    [DataType(DataType.Date)]
    [DateNotEarlierThan(nameof(StartDate))]
    public DateTime? EndDate { get; set; }

    [Display(Name = "Статус")]
    [Required(ErrorMessage = "Оберіть статус.")]
    [EnumDataType(typeof(ProjectStatus), ErrorMessage = "Оберіть статус зі списку.")]
    public ProjectStatus Status { get; set; } = ProjectStatus.Planned;

    [Display(Name = "Пріоритет")]
    [Required(ErrorMessage = "Оберіть пріоритет.")]
    [EnumDataType(typeof(ProjectPriority), ErrorMessage = "Оберіть пріоритет зі списку.")]
    public ProjectPriority Priority { get; set; } = ProjectPriority.Medium;

    [Display(Name = "Бюджет, грн")]
    [DataType(DataType.Currency)]
    [Required(ErrorMessage = "Вкажіть бюджет.")]
    [Range(0, 1_000_000_000, ErrorMessage = "Бюджет має бути в межах від {1} до {2} грн.")]
    public decimal Budget { get; set; }

    /// <summary>Команда проєкту (зв'язок багато-до-багатьох через ProjectAssignment).</summary>
    [JsonIgnore]
    public ICollection<ProjectAssignment> Assignments { get; set; } = new List<ProjectAssignment>();

    /// <summary>Перевірка бізнес-правил, які стосуються кількох полів одночасно (рівень моделі).</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status == ProjectStatus.Completed && EndDate is null)
        {
            yield return new ValidationResult(
                "Для завершеного проєкту потрібно вказати дату завершення.", [nameof(EndDate)]);
        }

        if (Status == ProjectStatus.Completed && EndDate > DateTime.Today)
        {
            yield return new ValidationResult(
                "Проєкт не може мати статус «Завершено», якщо дата завершення ще не настала.", [nameof(Status), nameof(EndDate)]);
        }

        if (Status == ProjectStatus.Planned && StartDate < DateTime.Today.AddYears(-1))
        {
            yield return new ValidationResult(
                "Запланований проєкт не може мати дату початку, давнішу за рік від сьогодні.", [nameof(StartDate)]);
        }
    }
}
