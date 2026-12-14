using Microsoft.EntityFrameworkCore;
using ProjectManager.EmployeesService.Models;

namespace ProjectManager.EmployeesService.Data;

/// <summary>Власна БД сервісу співробітників (database per service).</summary>
public class EmployeesDbContext(DbContextOptions<EmployeesDbContext> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();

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
    }

    /// <summary>Демонстраційні дані (ті самі, що в ЛР1–5; ідентифікатори 1–9).</summary>
    public static void Seed(EmployeesDbContext db)
    {
        if (db.Employees.Any()) return;

        db.Employees.AddRange(
            new Employee { FirstName = "Олена",   LastName = "Коваленко",  Email = "olena.kovalenko@pm.local",   Phone = "+380671234501", Position = "Керівник проєктів",     Department = Department.Management,       HireDate = new DateTime(2019, 3, 11) },
            new Employee { FirstName = "Андрій",  LastName = "Шевчук",     Email = "andrii.shevchuk@pm.local",   Phone = "+380671234502", Position = "Senior .NET розробник", Department = Department.Development,      HireDate = new DateTime(2020, 6, 1) },
            new Employee { FirstName = "Марія",   LastName = "Бондаренко", Email = "maria.bondarenko@pm.local",  Phone = "+380671234503", Position = "Frontend розробник",    Department = Department.Development,      HireDate = new DateTime(2021, 9, 15) },
            new Employee { FirstName = "Ігор",    LastName = "Мельник",    Email = "ihor.melnyk@pm.local",       Phone = "+380671234504", Position = "QA інженер",            Department = Department.QualityAssurance, HireDate = new DateTime(2021, 2, 1) },
            new Employee { FirstName = "Софія",   LastName = "Ткаченко",   Email = "sofiia.tkachenko@pm.local",  Phone = "+380671234505", Position = "UI/UX дизайнер",        Department = Department.Design,           HireDate = new DateTime(2022, 4, 18) },
            new Employee { FirstName = "Дмитро",  LastName = "Кравченко",  Email = "dmytro.kravchenko@pm.local", Phone = "+380671234506", Position = "DevOps інженер",        Department = Department.DevOps,           HireDate = new DateTime(2020, 11, 23) },
            new Employee { FirstName = "Наталія", LastName = "Олійник",    Email = "nataliia.oliinyk@pm.local",  Phone = "+380671234507", Position = "Бізнес-аналітик",       Department = Department.Analytics,        HireDate = new DateTime(2023, 1, 9) },
            new Employee { FirstName = "Тарас",   LastName = "Лисенко",    Email = "taras.lysenko@pm.local",     Phone = "+380671234508", Position = "Junior .NET розробник", Department = Department.Development,      HireDate = new DateTime(2024, 7, 1) },
            new Employee { FirstName = "Юлія",    LastName = "Савченко",   Email = "yuliia.savchenko@pm.local",  Phone = "+380671234509", Position = "QA інженер",            Department = Department.QualityAssurance, HireDate = new DateTime(2018, 5, 14), IsActive = false });
        db.SaveChanges();
    }
}
