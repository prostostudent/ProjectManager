using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectManager.Web.Models;

/// <summary>Співробітник компанії.</summary>
public class Employee
{
    public int Id { get; set; }

    [Display(Name = "Ім'я")]
    public string FirstName { get; set; } = string.Empty;

    [Display(Name = "Прізвище")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Телефон")]
    public string? Phone { get; set; }

    [Display(Name = "Посада")]
    public string Position { get; set; } = string.Empty;

    [Display(Name = "Відділ")]
    public Department Department { get; set; }

    [Display(Name = "Дата прийому")]
    [DataType(DataType.Date)]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Display(Name = "Працює")]
    public bool IsActive { get; set; } = true;

    /// <summary>Призначення співробітника до проєктів (зв'язок багато-до-багатьох).</summary>
    public ICollection<ProjectAssignment> Assignments { get; set; } = new List<ProjectAssignment>();

    [NotMapped]
    [Display(Name = "ПІБ")]
    public string FullName => $"{LastName} {FirstName}";
}
