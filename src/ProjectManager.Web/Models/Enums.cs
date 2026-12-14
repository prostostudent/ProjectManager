using System.ComponentModel.DataAnnotations;

namespace ProjectManager.Web.Models;

/// <summary>Відділ, у якому працює співробітник.</summary>
public enum Department
{
    [Display(Name = "Розробка")] Development,
    [Display(Name = "Тестування (QA)")] QualityAssurance,
    [Display(Name = "Дизайн")] Design,
    [Display(Name = "Аналітика")] Analytics,
    [Display(Name = "DevOps")] DevOps,
    [Display(Name = "Менеджмент")] Management
}

/// <summary>Стан проєкту.</summary>
public enum ProjectStatus
{
    [Display(Name = "Заплановано")] Planned,
    [Display(Name = "В роботі")] InProgress,
    [Display(Name = "Призупинено")] OnHold,
    [Display(Name = "Завершено")] Completed,
    [Display(Name = "Скасовано")] Cancelled
}

/// <summary>Пріоритет проєкту.</summary>
public enum ProjectPriority
{
    [Display(Name = "Низький")] Low,
    [Display(Name = "Середній")] Medium,
    [Display(Name = "Високий")] High,
    [Display(Name = "Критичний")] Critical
}
