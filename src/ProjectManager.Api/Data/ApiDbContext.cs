using Microsoft.EntityFrameworkCore;
using ProjectManager.Api.Models;

namespace ProjectManager.Api.Data;

/// <summary>Контекст БД Web API: Employee (1) ──&lt; ProjectAssignment &gt;── (1) Project.</summary>
public class ApiDbContext : DbContext
{
    public ApiDbContext(DbContextOptions<ApiDbContext> options) : base(options)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectAssignment> ProjectAssignments => Set<ProjectAssignment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
            p.Property(x => x.Budget).HasConversion<double>(); // SQLite: сортування/агрегування decimal
            p.HasIndex(x => x.Name);
        });

        modelBuilder.Entity<ProjectAssignment>(a =>
        {
            a.ToTable("ProjectAssignments");
            a.HasKey(x => new { x.EmployeeId, x.ProjectId });
            a.Property(x => x.Role).HasMaxLength(60).IsRequired();
            a.HasOne(x => x.Employee).WithMany(e => e.Assignments).HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            a.HasOne(x => x.Project).WithMany(p => p.Assignments).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
