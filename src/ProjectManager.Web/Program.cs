using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// ---------- ЛР1: підключення БД (EF Core + SQLite) ----------
// Файл БД зберігається у папці App_Data проєкту. Для SQL Server достатньо замінити UseSqlite на UseSqlServer.
var dbFile = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "projectmanager.db");
Directory.CreateDirectory(Path.GetDirectoryName(dbFile)!);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!
    .Replace("{DbPath}", dbFile);

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddControllersWithViews();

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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
