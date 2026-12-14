using System.ComponentModel.DataAnnotations;
using ProjectManager.BuildingBlocks;
using ProjectManager.EmployeesService.Models;

namespace ProjectManager.EmployeesService.Dtos;

/// <summary>Співробітник.</summary>
public class EmployeeDto
{
    /// <example>1</example>
    public int Id { get; set; }
    /// <example>Олена</example>
    public string FirstName { get; set; } = string.Empty;
    /// <example>Коваленко</example>
    public string LastName { get; set; } = string.Empty;
    /// <example>Коваленко Олена</example>
    public string FullName { get; set; } = string.Empty;
    /// <example>olena.kovalenko@pm.local</example>
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    /// <example>Керівник проєктів</example>
    public string Position { get; set; } = string.Empty;
    public Department Department { get; set; }
    public DateTime HireDate { get; set; }
    public bool IsActive { get; set; }

    public static EmployeeDto From(Employee e) => new()
    {
        Id = e.Id,
        FirstName = e.FirstName,
        LastName = e.LastName,
        FullName = $"{e.LastName} {e.FirstName}",
        Email = e.Email,
        Phone = e.Phone,
        Position = e.Position,
        Department = e.Department,
        HireDate = e.HireDate,
        IsActive = e.IsActive
    };
}

/// <summary>Дані для створення або зміни співробітника.</summary>
public class EmployeeInputDto : IValidatableObject
{
    private const string NamePattern = @"^[A-Za-zА-Яа-яҐґЄєІіЇїЁё'’ \-]+$";

    /// <example>Іван</example>
    [Required(ErrorMessage = "Вкажіть ім'я.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Ім'я має містити від {2} до {1} символів.")]
    [RegularExpression(NamePattern, ErrorMessage = "Ім'я може містити лише літери, апостроф, пробіл та дефіс.")]
    public string FirstName { get; set; } = string.Empty;

    /// <example>Петренко</example>
    [Required(ErrorMessage = "Вкажіть прізвище.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Прізвище має містити від {2} до {1} символів.")]
    [RegularExpression(NamePattern, ErrorMessage = "Прізвище може містити лише літери, апостроф, пробіл та дефіс.")]
    public string LastName { get; set; } = string.Empty;

    /// <example>ivan.petrenko@pm.local</example>
    [Required(ErrorMessage = "Вкажіть email.")]
    [EmailAddress(ErrorMessage = "Некоректний формат email.")]
    [StringLength(100, ErrorMessage = "Email не може бути довшим за {1} символів.")]
    public string Email { get; set; } = string.Empty;

    /// <example>+380501112233</example>
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")]
    public string? Phone { get; set; }

    /// <example>Middle .NET розробник</example>
    [Required(ErrorMessage = "Вкажіть посаду.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Посада має містити від {2} до {1} символів.")]
    public string Position { get; set; } = string.Empty;

    /// <example>Development</example>
    [Required(ErrorMessage = "Оберіть відділ.")]
    public Department? Department { get; set; }

    /// <example>2025-09-01</example>
    [Required(ErrorMessage = "Вкажіть дату прийому на роботу.")]
    public DateTime? HireDate { get; set; }

    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (HireDate?.Date > DateTime.Today)
            yield return new ValidationResult("Дата прийому не може бути в майбутньому.", [nameof(HireDate)]);
        if (Department.HasValue && !Enum.IsDefined(Department.Value))
            yield return new ValidationResult("Невідомий відділ.", [nameof(Department)]);
    }

    public void ApplyTo(Employee e)
    {
        e.FirstName = FirstName.Trim();
        e.LastName = LastName.Trim();
        e.Email = Email.Trim();
        e.Phone = string.IsNullOrWhiteSpace(Phone) ? null : Phone.Trim();
        e.Position = Position.Trim();
        e.Department = Department!.Value;
        e.HireDate = HireDate!.Value.AsDate();
        e.IsActive = IsActive;
    }
}
