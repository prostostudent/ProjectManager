using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;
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
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseSession(); // ЛР2: викликається до UseAuthorization і до мапінгу контролерів

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
