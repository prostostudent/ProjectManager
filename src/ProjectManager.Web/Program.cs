using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;
using ProjectManager.Web.Hubs;
using ProjectManager.Web.Infrastructure;
using ProjectManager.Web.Models;
using ProjectManager.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- ЛР1: підключення БД (EF Core + SQLite) ----------
// Файл БД зберігається у папці App_Data проєкту. Для SQL Server достатньо замінити UseSqlite на UseSqlServer.
var dbFile = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "projectmanager.db");
Directory.CreateDirectory(Path.GetDirectoryName(dbFile)!);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!
    .Replace("{DbPath}", dbFile);

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddControllersWithViews(options =>
{
    // ЛР2: українські повідомлення про помилки зв'язування моделі (замість стандартних англійських).
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Поле є обов'язковим.");
    m.SetMissingBindRequiredValueAccessor(field => $"Не передано значення для поля «{field}».");
    m.SetMissingKeyOrValueAccessor(() => "Значення є обов'язковим.");
    m.SetAttemptedValueIsInvalidAccessor((value, field) => $"Значення «{value}» некоректне для поля «{field}».");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Значення «{value}» некоректне.");
    m.SetUnknownValueIsInvalidAccessor(field => $"Некоректне значення поля «{field}».");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Некоректне значення.");
    m.SetValueIsInvalidAccessor(value => $"Значення «{value}» некоректне.");
    m.SetValueMustBeANumberAccessor(field => $"Поле «{field}» має бути числом.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Значення має бути числом.");
});

// ---------- ЛР2: сесії ----------
// Session state зберігається на сервері (у IDistributedCache, тут — у пам'яті процесу),
// у браузер передається лише cookie з ідентифікатором сесії.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".ProjectManager.Session";
    options.IdleTimeout = TimeSpan.FromMinutes(30); // час життя сесії без активності
    options.Cookie.HttpOnly = true;                 // cookie недоступна з JavaScript
    options.Cookie.IsEssential = true;              // потрібна для роботи застосунку (GDPR)
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IFormDraftService, SessionFormDraftService>();

// ---------- ЛР3: автентифікація та авторизація на основі ASP.NET Core Identity ----------
// Індивідуальні облікові записи зберігаються в БД проєкту (таблиці AspNet*), ролі — через IdentityRole.
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;                    // блокування після 5 невдалих спроб
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<UkrainianIdentityErrorDescriber>();

// Cookie автентифікації: куди перенаправляти неавторизованих користувачів.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = ".ProjectManager.Auth";
    options.Cookie.HttpOnly = true;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// Політики авторизації (розмежування доступу до ресурсів).
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.CanEdit, p => p.RequireAuthenticatedUser())
    .AddPolicy(Policies.CanDelete, p => p.RequireRole(AppRoles.Admin, AppRoles.Manager))
    .AddPolicy(Policies.AdminOnly, p => p.RequireRole(AppRoles.Admin));

// ---------- ЛР4: SignalR — чати проєктів у реальному часі ----------
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);   // ping від сервера
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
    options.MaximumReceiveMessageSize = 32 * 1024;          // текстові повідомлення; файли — через HTTP POST
});
builder.Services.AddScoped<IProjectChatService, ProjectChatService>();
builder.Services.AddScoped<ProjectChatNotifier>();
builder.Services.AddSingleton<ChatPresenceTracker>();
builder.Services.AddSingleton<ChatFileStorage>();

var app = builder.Build();

// ---------- Культура: українські дати, але десятковий роздільник «.» (для коректного зв'язування input type=number) ----------
var culture = (CultureInfo)CultureInfo.GetCultureInfo("uk-UA").Clone();
culture.NumberFormat.NumberDecimalSeparator = ".";
culture.NumberFormat.CurrencyDecimalSeparator = ".";
var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = [culture],
    SupportedUICultures = [culture]
};
localizationOptions.RequestCultureProviders.Clear();
app.UseRequestLocalization(localizationOptions);

// ---------- Застосування міграцій та початкове наповнення БД ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    DbInitializer.Initialize(db);
    await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration); // ЛР3: ролі та адміністратор
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseSession(); // ЛР2: викликається до UseAuthorization і до мапінгу контролерів

app.UseAuthentication(); // ЛР3: відновлення користувача (HttpContext.User) з cookie
app.UseAuthorization();  // ЛР3: перевірка [Authorize] / політик

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapHub<ProjectChatHub>(ProjectChatHub.Route); // ЛР4: /hubs/project-chat

app.Run();
