using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using ProjectManager.Web.Validation;

namespace ProjectManager.Web.Models;

/// <summary>Співробітник компанії.</summary>
public class Employee
{
    /// <summary>Літери (латиниця, кирилиця), апостроф, пробіл, дефіс.</summary>
    public const string NamePattern = @"^[A-Za-zА-Яа-яҐґЄєІіЇїЁё'’ \-]+$";

    public int Id { get; set; }

    [Display(Name = "Ім'я")]
    [Required(ErrorMessage = "Вкажіть ім'я.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Ім'я має містити від {2} до {1} символів.")]
    [RegularExpression(NamePattern, ErrorMessage = "Ім'я може містити лише літери, апостроф, пробіл та дефіс.")]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Прізвище")]
    [Required(ErrorMessage = "Вкажіть прізвище.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Прізвище має містити від {2} до {1} символів.")]
    [RegularExpression(NamePattern, ErrorMessage = "Прізвище може містити лише літери, апостроф, пробіл та дефіс.")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    [Required(ErrorMessage = "Вкажіть email.")]
    [EmailAddress(ErrorMessage = "Некоректний формат email.")]
    [StringLength(100, ErrorMessage = "Email не може бути довшим за {1} символів.")]
    [Remote(action: "VerifyEmail", controller: "Employees", AdditionalFields = nameof(Id),
        ErrorMessage = "Співробітник з таким email вже існує.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Телефон")]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")]
    public string? Phone { get; set; }

    [Display(Name = "Посада")]
    [Required(ErrorMessage = "Вкажіть посаду.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Посада має містити від {2} до {1} символів.")]
    public string Position { get; set; } = string.Empty;

    [Display(Name = "Відділ")]
    [Required(ErrorMessage = "Оберіть відділ.")]
    [EnumDataType(typeof(Department), ErrorMessage = "Оберіть відділ зі списку.")]
    public Department Department { get; set; }

    [Display(Name = "Дата прийому")]
    [DataType(DataType.Date)]
    [Required(ErrorMessage = "Вкажіть дату прийому на роботу.")]
    [NotInFuture]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Display(Name = "Працює")]
    public bool IsActive { get; set; } = true;

    /// <summary>Призначення співробітника до проєктів (зв'язок багато-до-багатьох).</summary>
    [JsonIgnore]
    public ICollection<ProjectAssignment> Assignments { get; set; } = new List<ProjectAssignment>();

    [NotMapped]
    [Display(Name = "ПІБ")]
    public string FullName => $"{LastName} {FirstName}";
}
