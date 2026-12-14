using ProjectManager.Web.Models;

namespace ProjectManager.Web.Data;

/// <summary>Початкове наповнення БД демонстраційними даними (виконується, якщо таблиці порожні).</summary>
public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        if (context.Employees.Any() || context.Projects.Any())
        {
            return; // БД вже заповнена
        }

        var employees = new[]
        {
            new Employee { FirstName = "Олена",   LastName = "Коваленко",  Email = "olena.kovalenko@pm.local",   Phone = "+380671234501", Position = "Керівник проєктів",       Department = Department.Management,       HireDate = new DateTime(2019, 3, 11) },
            new Employee { FirstName = "Андрій",  LastName = "Шевчук",     Email = "andrii.shevchuk@pm.local",   Phone = "+380671234502", Position = "Senior .NET розробник",   Department = Department.Development,      HireDate = new DateTime(2020, 6, 1) },
            new Employee { FirstName = "Марія",   LastName = "Бондаренко", Email = "maria.bondarenko@pm.local",  Phone = "+380671234503", Position = "Frontend розробник",      Department = Department.Development,      HireDate = new DateTime(2021, 9, 15) },
            new Employee { FirstName = "Ігор",    LastName = "Мельник",    Email = "ihor.melnyk@pm.local",       Phone = "+380671234504", Position = "QA інженер",              Department = Department.QualityAssurance, HireDate = new DateTime(2021, 2, 1) },
            new Employee { FirstName = "Софія",   LastName = "Ткаченко",   Email = "sofiia.tkachenko@pm.local",  Phone = "+380671234505", Position = "UI/UX дизайнер",          Department = Department.Design,           HireDate = new DateTime(2022, 4, 18) },
            new Employee { FirstName = "Дмитро",  LastName = "Кравченко",  Email = "dmytro.kravchenko@pm.local", Phone = "+380671234506", Position = "DevOps інженер",          Department = Department.DevOps,           HireDate = new DateTime(2020, 11, 23) },
            new Employee { FirstName = "Наталія", LastName = "Олійник",    Email = "nataliia.oliinyk@pm.local",  Phone = "+380671234507", Position = "Бізнес-аналітик",         Department = Department.Analytics,        HireDate = new DateTime(2023, 1, 9) },
            new Employee { FirstName = "Тарас",   LastName = "Лисенко",    Email = "taras.lysenko@pm.local",     Phone = "+380671234508", Position = "Junior .NET розробник",   Department = Department.Development,      HireDate = new DateTime(2024, 7, 1) },
            new Employee { FirstName = "Юлія",    LastName = "Савченко",   Email = "yuliia.savchenko@pm.local",  Phone = "+380671234509", Position = "QA інженер",              Department = Department.QualityAssurance, HireDate = new DateTime(2018, 5, 14), IsActive = false },
        };
        context.Employees.AddRange(employees);

        var projects = new[]
        {
            new Project { Name = "CRM для відділу продажів",        Description = "Система обліку клієнтів, угод та воронки продажів з інтеграцією телефонії.",              StartDate = new DateTime(2026, 2, 1),  EndDate = new DateTime(2026, 12, 31), Status = ProjectStatus.InProgress, Priority = ProjectPriority.High,     Budget = 850_000m },
            new Project { Name = "Мобільний застосунок доставки",   Description = "Застосунок для замовлення та відстеження доставки (iOS/Android) з бекендом на ASP.NET Core.", StartDate = new DateTime(2026, 4, 15), EndDate = new DateTime(2027, 3, 31),  Status = ProjectStatus.InProgress, Priority = ProjectPriority.Critical, Budget = 1_200_000m },
            new Project { Name = "Корпоративний портал",            Description = "Внутрішній портал з новинами, базою знань та довідником співробітників.",                StartDate = new DateTime(2025, 3, 1),  EndDate = new DateTime(2025, 11, 30), Status = ProjectStatus.Completed,  Priority = ProjectPriority.Medium,   Budget = 400_000m },
            new Project { Name = "Міграція інфраструктури в хмару", Description = "Перенесення сервісів компанії в хмарне середовище, налаштування CI/CD та моніторингу.",   StartDate = new DateTime(2027, 1, 10), EndDate = null,                       Status = ProjectStatus.Planned,    Priority = ProjectPriority.High,     Budget = 650_000m },
            new Project { Name = "Аналітична BI-платформа",         Description = "Збір та візуалізація ключових показників бізнесу.",                                       StartDate = new DateTime(2026, 6, 1),  EndDate = null,                       Status = ProjectStatus.OnHold,     Priority = ProjectPriority.Low,      Budget = 300_000m },
        };
        context.Projects.AddRange(projects);
        context.SaveChanges();

        ProjectAssignment A(int emp, int proj, string role, int alloc, DateTime date) => new()
        {
            EmployeeId = employees[emp].Id,
            ProjectId = projects[proj].Id,
            Role = role,
            AllocationPercent = alloc,
            AssignedDate = date
        };

        context.ProjectAssignments.AddRange(
            A(0, 0, "Менеджер проєкту", 50, new DateTime(2026, 2, 1)),
            A(1, 0, "Технічний лідер", 60, new DateTime(2026, 2, 1)),
            A(2, 0, "Frontend розробник", 100, new DateTime(2026, 2, 10)),
            A(3, 0, "Тестувальник", 50, new DateTime(2026, 3, 1)),
            A(6, 0, "Бізнес-аналітик", 40, new DateTime(2026, 2, 1)),
            A(0, 1, "Менеджер проєкту", 50, new DateTime(2026, 4, 15)),
            A(1, 1, "Backend розробник", 40, new DateTime(2026, 4, 15)),
            A(4, 1, "Дизайнер", 80, new DateTime(2026, 4, 20)),
            A(7, 1, "Backend розробник", 100, new DateTime(2026, 7, 1)),
            A(3, 1, "Тестувальник", 50, new DateTime(2026, 5, 1)),
            A(5, 1, "DevOps інженер", 30, new DateTime(2026, 5, 1)),
            A(2, 1, "Frontend розробник", 30, new DateTime(2026, 9, 1)),
            A(2, 2, "Frontend розробник", 100, new DateTime(2025, 3, 1)),
            A(8, 2, "Тестувальник", 100, new DateTime(2025, 3, 15)),
            A(5, 3, "Технічний лідер", 70, new DateTime(2026, 12, 1)),
            A(6, 4, "Бізнес-аналітик", 60, new DateTime(2026, 6, 1))
        );
        context.SaveChanges();
    }
}
