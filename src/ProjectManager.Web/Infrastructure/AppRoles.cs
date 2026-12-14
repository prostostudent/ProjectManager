namespace ProjectManager.Web.Infrastructure;

/// <summary>Ролі користувачів системи.</summary>
public static class AppRoles
{
    /// <summary>Адміністратор: усі права та адмін-панель керування користувачами.</summary>
    public const string Admin = "Admin";

    /// <summary>Менеджер: може видаляти співробітників, проєкти та призначення.</summary>
    public const string Manager = "Manager";

    /// <summary>Звичайний користувач (призначається під час самостійної реєстрації): створення та редагування.</summary>
    public const string User = "User";

    public static readonly string[] All = [Admin, Manager, User];

    public static string DisplayName(string role) => role switch
    {
        Admin => "Адміністратор",
        Manager => "Менеджер",
        User => "Користувач",
        _ => role
    };

    public static string BadgeClass(string role) => role switch
    {
        Admin => "text-bg-danger",
        Manager => "text-bg-primary",
        User => "text-bg-secondary",
        _ => "text-bg-light border"
    };
}

/// <summary>Іменовані політики авторизації (реєструються в Program.cs).</summary>
public static class Policies
{
    /// <summary>Вносити та редагувати дані можуть лише автентифіковані користувачі.</summary>
    public const string CanEdit = nameof(CanEdit);

    /// <summary>Видаляти дані можуть адміністратори та менеджери.</summary>
    public const string CanDelete = nameof(CanDelete);

    /// <summary>Доступ до адмін-панелі.</summary>
    public const string AdminOnly = nameof(AdminOnly);
}
