using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Infrastructure;
using ProjectManager.Web.Models;

namespace ProjectManager.Web.Data;

/// <summary>Створення ролей та облікового запису адміністратора під час першого запуску.</summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentitySeeder));

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Обліковий запис адміністратора (дані — у розділі "SeedAdmin" файлу appsettings.json).
        var section = configuration.GetSection("SeedAdmin");
        var email = section["Email"];
        var password = section["Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = section["FullName"] ?? "Адміністратор"
            };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Не вдалося створити адміністратора: {Errors}",
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);

        await SeedDemoUsersAsync(services, configuration, userManager, logger);
    }

    /// <summary>
    /// ЛР4: демонстраційні облікові записи співробітників (розділ "DemoUsers" в appsettings.json),
    /// пов'язані зі співробітниками за email, та кілька повідомлень у чаті першого проєкту.
    /// </summary>
    private static async Task SeedDemoUsersAsync(IServiceProvider services, IConfiguration configuration,
        UserManager<ApplicationUser> userManager, ILogger logger)
    {
        var section = configuration.GetSection("DemoUsers");
        var password = section["Password"];
        var users = section.GetSection("Users").GetChildren().ToList();
        if (string.IsNullOrWhiteSpace(password) || users.Count == 0) return;

        var db = services.GetRequiredService<AppDbContext>();

        foreach (var item in users)
        {
            var email = item["Email"];
            if (string.IsNullOrWhiteSpace(email) || await userManager.FindByEmailAsync(email) is not null) continue;

            var employee = await db.Employees.FirstOrDefaultAsync(e => e.Email == email);
            if (employee is null || await db.Users.AnyAsync(u => u.EmployeeId == employee.Id)) continue;

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = $"{employee.FirstName} {employee.LastName}",
                EmployeeId = employee.Id
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogError("Не вдалося створити демо-користувача {Email}: {Errors}", email,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                continue;
            }
            await userManager.AddToRoleAsync(user, item["Role"] is { Length: > 0 } role && AppRoles.All.Contains(role) ? role : AppRoles.User);
        }

        await SeedDemoChatAsync(db);
    }

    private static async Task SeedDemoChatAsync(AppDbContext db)
    {
        if (await db.ChatMessages.AnyAsync()) return;

        // Перший проєкт, у якому є хоча б два учасники з обліковими записами.
        var members = await (
                from a in db.ProjectAssignments
                join u in db.Users on (int?)a.EmployeeId equals u.EmployeeId
                orderby a.ProjectId, a.AssignedDate
                select new { a.ProjectId, UserId = u.Id, Name = u.FullName })
            .ToListAsync();

        var project = members.GroupBy(m => m.ProjectId).FirstOrDefault(g => g.Count() >= 2);
        if (project is null) return;

        var people = project.ToList();
        var lines = new[]
        {
            "Вітаю, команда! Тут обговорюємо завдання проєкту.",
            "Привіт! Сьогодні беру завдання з інтеграції телефонії.",
            "Я доробляю форму картки клієнта, до вечора буде на рев'ю.",
            "Чудово. Нагадую: демо для замовника в п'ятницю о 14:00."
        };

        var start = DateTime.UtcNow.AddHours(-3);
        for (var i = 0; i < lines.Length; i++)
        {
            var sender = people[i % people.Count];
            db.ChatMessages.Add(new ChatMessage
            {
                ProjectId = project.Key,
                SenderId = sender.UserId,
                SenderName = sender.Name,
                Text = lines[i],
                SentAt = start.AddMinutes(i * 7)
            });
        }
        await db.SaveChangesAsync();
    }
}
