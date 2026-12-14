using System.ComponentModel.DataAnnotations;

namespace ProjectManager.AssignmentsService.Dtos;

/// <summary>Призначення. Імена співробітника й проєкту підтягуються з інших сервісів (null, якщо сервіс недоступний).</summary>
public class AssignmentDto
{
    /// <example>2</example>
    public int EmployeeId { get; set; }
    /// <example>Шевчук Андрій</example>
    public string? EmployeeName { get; set; }
    /// <example>1</example>
    public int ProjectId { get; set; }
    /// <example>CRM для відділу продажів</example>
    public string? ProjectName { get; set; }
    /// <example>Технічний лідер</example>
    public string Role { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; }
    /// <example>60</example>
    public int AllocationPercent { get; set; }
}

/// <summary>Участь співробітника в проєкті.</summary>
public class EmployeeProjectDto
{
    public int ProjectId { get; set; }
    public string? ProjectName { get; set; }
    /// <example>InProgress</example>
    public string? Status { get; set; }
    public string Role { get; set; } = string.Empty;
    public int AllocationPercent { get; set; }
    public DateTime AssignedDate { get; set; }
}

/// <summary>Дані для призначення співробітника до проєкту.</summary>
public class AssignmentCreateDto
{
    /// <example>5</example>
    [Required(ErrorMessage = "Оберіть співробітника.")]
    [Range(1, int.MaxValue, ErrorMessage = "Оберіть співробітника.")]
    public int? EmployeeId { get; set; }

    /// <example>Дизайнер</example>
    [Required(ErrorMessage = "Вкажіть роль у проєкті.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Роль має містити від {2} до {1} символів.")]
    public string Role { get; set; } = string.Empty;

    /// <summary>Дата призначення (якщо не вказано — сьогодні).</summary>
    public DateTime? AssignedDate { get; set; }

    /// <example>50</example>
    [Required(ErrorMessage = "Вкажіть зайнятість.")]
    [Range(1, 100, ErrorMessage = "Зайнятість має бути від {1} до {2}%.")]
    public int? AllocationPercent { get; set; }
}

/// <summary>Дані для зміни призначення.</summary>
public class AssignmentUpdateDto
{
    /// <example>Технічний лідер</example>
    [Required(ErrorMessage = "Вкажіть роль у проєкті.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Роль має містити від {2} до {1} символів.")]
    public string Role { get; set; } = string.Empty;

    /// <example>2026-02-01</example>
    [Required(ErrorMessage = "Вкажіть дату призначення.")]
    public DateTime? AssignedDate { get; set; }

    /// <example>80</example>
    [Required(ErrorMessage = "Вкажіть зайнятість.")]
    [Range(1, 100, ErrorMessage = "Зайнятість має бути від {1} до {2}%.")]
    public int? AllocationPercent { get; set; }
}
