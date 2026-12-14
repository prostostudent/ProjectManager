using Microsoft.EntityFrameworkCore;
using ProjectManager.ProjectsService.Models;

namespace ProjectManager.ProjectsService.Data;

/// <summary>Власна БД сервісу проєктів (database per service).</summary>
public class ProjectsDbContext(DbContextOptions<ProjectsDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Project>(p =>
        {
            p.ToTable("Projects");
            p.Property(x => x.Name).HasMaxLength(100).IsRequired();
            p.Property(x => x.Description).HasMaxLength(1000);
            p.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            p.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            p.Property(x => x.Budget).HasConversion<double>();
            p.HasIndex(x => x.Name);
        });
    }

    /// <summary>Демонстраційні дані (ті самі, що в ЛР1–5; ідентифікатори 1–5).</summary>
    public static void Seed(ProjectsDbContext db)
    {
        if (db.Projects.Any()) return;

        db.Projects.AddRange(
            new Project { Name = "CRM для відділу продажів",        Description = "Система обліку клієнтів, угод та воронки продажів з інтеграцією телефонії.",              StartDate = new DateTime(2026, 2, 1),  EndDate = new DateTime(2026, 12, 31), Status = ProjectStatus.InProgress, Priority = ProjectPriority.High,     Budget = 850_000m },
            new Project { Name = "Мобільний застосунок доставки",   Description = "Застосунок для замовлення та відстеження доставки (iOS/Android) з бекендом на ASP.NET Core.", StartDate = new DateTime(2026, 4, 15), EndDate = new DateTime(2027, 3, 31),  Status = ProjectStatus.InProgress, Priority = ProjectPriority.Critical, Budget = 1_200_000m },
            new Project { Name = "Корпоративний портал",            Description = "Внутрішній портал з новинами, базою знань та довідником співробітників.",                StartDate = new DateTime(2025, 3, 1),  EndDate = new DateTime(2025, 11, 30), Status = ProjectStatus.Completed,  Priority = ProjectPriority.Medium,   Budget = 400_000m },
            new Project { Name = "Міграція інфраструктури в хмару", Description = "Перенесення сервісів компанії в хмарне середовище, налаштування CI/CD та моніторингу.",   StartDate = new DateTime(2027, 1, 10), EndDate = null,                       Status = ProjectStatus.Planned,    Priority = ProjectPriority.High,     Budget = 650_000m },
            new Project { Name = "Аналітична BI-платформа",         Description = "Збір та візуалізація ключових показників бізнесу.",                                       StartDate = new DateTime(2026, 6, 1),  EndDate = null,                       Status = ProjectStatus.OnHold,     Priority = ProjectPriority.Low,      Budget = 300_000m });
        db.SaveChanges();
    }
}
