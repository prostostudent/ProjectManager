using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Models;

namespace ProjectManager.Web.Data;

/// <summary>
/// Контекст БД інформаційної системи «Менеджер проєктів».
/// Employee (1) ──&lt; ProjectAssignment &gt;── (1) Project  — зв'язок багато-до-багатьох.
/// ЛР3: успадковується від IdentityDbContext — у тій самій БД зберігаються таблиці AspNetUsers,
/// AspNetRoles, AspNetUserRoles, AspNetUserClaims тощо.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectAssignment> ProjectAssignments => Set<ProjectAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // конфігурація таблиць Identity

        modelBuilder.Entity<ApplicationUser>(u =>
        {
            u.Property(x => x.FullName).HasMaxLength(100);
        });

        modelBuilder.Entity<Employee>(e =>
        {
            e.ToTable("Employees");
            e.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(50).IsRequired();
            e.Property(x => x.Email).HasMaxLength(100).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Position).HasMaxLength(80).IsRequired();
            e.Property(x => x.Department).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Project>(p =>
        {
            p.ToTable("Projects");
            p.Property(x => x.Name).HasMaxLength(100).IsRequired();
            p.Property(x => x.Description).HasMaxLength(1000);
            p.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            p.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
            // SQLite не вміє сортувати/агрегувати decimal на рівні SQL, тому зберігаємо як REAL.
            p.Property(x => x.Budget).HasConversion<double>();
            p.HasIndex(x => x.Name);
        });

        modelBuilder.Entity<ProjectAssignment>(a =>
        {
            a.ToTable("ProjectAssignments");
            // Складений первинний ключ: один співробітник може бути призначений до проєкту лише один раз.
            a.HasKey(x => new { x.EmployeeId, x.ProjectId });
            a.Property(x => x.Role).HasMaxLength(60).IsRequired();

            a.HasOne(x => x.Employee)
                .WithMany(e => e.Assignments)
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            a.HasOne(x => x.Project)
                .WithMany(p => p.Assignments)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
