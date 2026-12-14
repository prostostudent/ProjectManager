using System.ComponentModel.DataAnnotations;
using System.Reflection;
using ProjectManager.Web.Models;

namespace ProjectManager.Web.Infrastructure;

/// <summary>Допоміжні методи для представлень: назви enum, CSS-класи бейджів.</summary>
public static class UiHelpers
{
    /// <summary>Повертає значення атрибута [Display(Name=...)] для елемента перерахування.</summary>
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }

    public static string BadgeClass(this ProjectStatus status) => status switch
    {
        ProjectStatus.Planned => "text-bg-secondary",
        ProjectStatus.InProgress => "text-bg-primary",
        ProjectStatus.OnHold => "text-bg-warning",
        ProjectStatus.Completed => "text-bg-success",
        ProjectStatus.Cancelled => "text-bg-dark",
        _ => "text-bg-light"
    };

    public static string BadgeClass(this ProjectPriority priority) => priority switch
    {
        ProjectPriority.Low => "text-bg-light border",
        ProjectPriority.Medium => "text-bg-info",
        ProjectPriority.High => "text-bg-warning",
        ProjectPriority.Critical => "text-bg-danger",
        _ => "text-bg-light"
    };

    /// <summary>Колір індикатора завантаженості співробітника.</summary>
    public static string WorkloadClass(int percent) => percent switch
    {
        > 100 => "bg-danger",
        >= 80 => "bg-warning",
        _ => "bg-success"
    };

    public static string Initials(string firstName, string lastName) =>
        $"{(lastName.Length > 0 ? lastName[0] : ' ')}{(firstName.Length > 0 ? firstName[0] : ' ')}".Trim();

    /// <summary>Пошук без урахування регістру (SQLite не вміє робити це для кирилиці на рівні SQL).</summary>
    public static bool ContainsCi(this string? source, string term) =>
        source is not null && source.Contains(term, StringComparison.CurrentCultureIgnoreCase);
}
