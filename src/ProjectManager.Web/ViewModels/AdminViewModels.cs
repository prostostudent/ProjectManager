using System.ComponentModel.DataAnnotations;

namespace ProjectManager.Web.ViewModels;

public class AdminUserRow
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = [];
    public DateTime RegisteredAt { get; set; }
    public bool IsLockedOut { get; set; }
    public bool IsCurrentUser { get; set; }
    public string? EmployeeName { get; set; }
    public int? EmployeeId { get; set; }
}

public class AdminUsersViewModel
{
    public List<AdminUserRow> Users { get; set; } = [];
    public string? Search { get; set; }
    public string? Role { get; set; }
    public int TotalUsers { get; set; }
    public int LockedUsers { get; set; }
    public Dictionary<string, int> RoleCounts { get; set; } = [];
}

public class AdminCreateUserViewModel
{
    [Display(Name = "Ім'я та прізвище")]
    [Required(ErrorMessage = "Вкажіть ім'я та прізвище.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Від {2} до {1} символів.")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    [Required(ErrorMessage = "Вкажіть email.")]
    [EmailAddress(ErrorMessage = "Некоректний формат email.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Пароль")]
    [Required(ErrorMessage = "Вкажіть пароль.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль має містити від {2} до {1} символів.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Ролі")]
    public List<string> SelectedRoles { get; set; } = [];

    /// <summary>ЛР4: співробітник, якому належить обліковий запис (дає доступ до чатів його проєктів).</summary>
    [Display(Name = "Співробітник")]
    public int? EmployeeId { get; set; }
}

public class AdminEditUserViewModel
{
    public string Id { get; set; } = string.Empty;

    [Display(Name = "Ім'я та прізвище")]
    [Required(ErrorMessage = "Вкажіть ім'я та прізвище.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Від {2} до {1} символів.")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    [Required(ErrorMessage = "Вкажіть email.")]
    [EmailAddress(ErrorMessage = "Некоректний формат email.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Ролі")]
    public List<string> SelectedRoles { get; set; } = [];

    /// <summary>ЛР4: співробітник, якому належить обліковий запис (дає доступ до чатів його проєктів).</summary>
    [Display(Name = "Співробітник")]
    public int? EmployeeId { get; set; }
}

public class AdminResetPasswordViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Новий пароль")]
    [Required(ErrorMessage = "Вкажіть новий пароль.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль має містити від {2} до {1} символів.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Display(Name = "Підтвердження пароля")]
    [Required(ErrorMessage = "Підтвердіть пароль.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Паролі не збігаються.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public record AdminRoleRow(string Name, int UsersCount, bool IsSystem);
