using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProjectManager.Web.Models;

/// <summary>
/// Призначення співробітника до проєкту — проміжна сутність зв'язку багато-до-багатьох
/// між <see cref="Employee"/> та <see cref="Project"/> з додатковими даними (роль, завантаженість).
/// Первинний ключ складений: (EmployeeId, ProjectId).
/// </summary>
public class ProjectAssignment
{
    [Display(Name = "Співробітник")]
    [Required(ErrorMessage = "Оберіть співробітника.")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть співробітника.")]
    public int EmployeeId { get; set; }

    [Display(Name = "Проєкт")]
    [Required(ErrorMessage = "Оберіть проєкт.")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть проєкт.")]
    public int ProjectId { get; set; }

    [Display(Name = "Роль у проєкті")]
    [Required(ErrorMessage = "Вкажіть роль співробітника у проєкті.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Роль має містити від {2} до {1} символів.")]
    public string Role { get; set; } = string.Empty;

    [Display(Name = "Дата призначення")]
    [DataType(DataType.Date)]
    [Required(ErrorMessage = "Вкажіть дату призначення.")]
    public DateTime AssignedDate { get; set; } = DateTime.Today;

    [Display(Name = "Завантаженість, %")]
    [Required(ErrorMessage = "Вкажіть завантаженість.")]
    [Range(1, 100, ErrorMessage = "Завантаженість має бути від {1} до {2}%.")]
    public int AllocationPercent { get; set; } = 100;

    [JsonIgnore]
    public Employee? Employee { get; set; }

    [JsonIgnore]
    public Project? Project { get; set; }
}
