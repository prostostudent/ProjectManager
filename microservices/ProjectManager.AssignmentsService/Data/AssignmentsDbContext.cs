using Microsoft.EntityFrameworkCore;
using ProjectManager.AssignmentsService.Models;

namespace ProjectManager.AssignmentsService.Data;

/// <summary>Власна БД сервісу призначень (database per service).</summary>
public class AssignmentsDbContext(DbContextOptions<AssignmentsDbContext> options) : DbContext(options)
{
    public DbSet<ProjectAssignment> Assignments => Set<ProjectAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProjectAssignment>(a =>
        {
            a.ToTable("ProjectAssignments");
            a.HasKey(x => new { x.EmployeeId, x.ProjectId }); // складений ключ: одне призначення на пару
            a.HasIndex(x => x.ProjectId);
            a.Property(x => x.Role).HasMaxLength(60).IsRequired();
        });
    }

    /// <summary>Демонстраційні призначення (ідентифікатори відповідають демо-даним інших сервісів).</summary>
    public static void Seed(AssignmentsDbContext db)
    {
        if (db.Assignments.Any()) return;

        ProjectAssignment A(int employeeId, int projectId, string role, int allocation, DateTime date) => new()
        {
            EmployeeId = employeeId, ProjectId = projectId, Role = role, AllocationPercent = allocation, AssignedDate = date
        };

        db.Assignments.AddRange(
            A(1, 1, "Менеджер проєкту", 50, new DateTime(2026, 2, 1)),
            A(2, 1, "Технічний лідер", 60, new DateTime(2026, 2, 1)),
            A(3, 1, "Frontend розробник", 100, new DateTime(2026, 2, 10)),
            A(4, 1, "Тестувальник", 50, new DateTime(2026, 3, 1)),
            A(7, 1, "Бізнес-аналітик", 40, new DateTime(2026, 2, 1)),
            A(1, 2, "Менеджер проєкту", 50, new DateTime(2026, 4, 15)),
            A(2, 2, "Backend розробник", 40, new DateTime(2026, 4, 15)),
            A(5, 2, "Дизайнер", 80, new DateTime(2026, 4, 20)),
            A(8, 2, "Backend розробник", 100, new DateTime(2026, 7, 1)),
            A(4, 2, "Тестувальник", 50, new DateTime(2026, 5, 1)),
            A(6, 2, "DevOps інженер", 30, new DateTime(2026, 5, 1)),
            A(3, 2, "Frontend розробник", 30, new DateTime(2026, 9, 1)),
            A(3, 3, "Frontend розробник", 100, new DateTime(2025, 3, 1)),
            A(9, 3, "Тестувальник", 100, new DateTime(2025, 3, 15)),
            A(6, 4, "Технічний лідер", 70, new DateTime(2026, 12, 1)),
            A(7, 5, "Бізнес-аналітик", 60, new DateTime(2026, 6, 1)));
        db.SaveChanges();
    }
}
