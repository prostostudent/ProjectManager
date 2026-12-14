using Microsoft.AspNetCore.Identity;

namespace ProjectManager.Web.Models;

/// <summary>Користувач системи (ASP.NET Core Identity, таблиця AspNetUsers) з додатковими полями.</summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>Ім'я та прізвище, що показуються в інтерфейсі.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Дата реєстрації в системі.</summary>
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}
