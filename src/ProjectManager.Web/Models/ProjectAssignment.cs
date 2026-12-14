using System.ComponentModel.DataAnnotations;

namespace ProjectManager.Web.Models;

/// <summary>
/// Призначення співробітника до проєкту — проміжна сутність зв'язку багато-до-багатьох
/// між <see cref="Employee"/> та <see cref="Project"/> з додатковими даними (роль, завантаженість).
/// Первинний ключ складений: (EmployeeId, ProjectId).
/// </summary>
public class ProjectAssignment
{
    [Display(Name = "Співробітник")]
    public int EmployeeId { get; set; }

    [Display(Name = "Проєкт")]
    public int ProjectId { get; set; }

    [Display(Name = "Роль у проєкті")]
    public string Role { get; set; } = string.Empty;

    [Display(Name = "Дата призначення")]
    [DataType(DataType.Date)]
    public DateTime AssignedDate { get; set; } = DateTime.Today;

    [Display(Name = "Завантаженість, %")]
    public int AllocationPercent { get; set; } = 100;

    public Employee? Employee { get; set; }
    public Project? Project { get; set; }
}
