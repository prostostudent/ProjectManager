using Microsoft.EntityFrameworkCore;
using ProjectManager.BuildingBlocks;
using ProjectManager.EmployeesService.Clients;
using ProjectManager.EmployeesService.Data;
using ProjectManager.EmployeesService.Repositories;

// ЛР6. Мікросервіс «Співробітники»: власна БД, Repository, Swagger.
const string Title = "Employees Service";

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults(Title, "Мікросервіс співробітників (ЛР6). Власна БД employees.db.");

builder.Services.AddDbContext<EmployeesDbContext>(o => o.UseSqlite(builder.SqliteConnectionString("employees.db")));
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();

// Типізований HttpClient до сервісу призначень (адреса — у appsettings.json, розділ Services).
builder.Services.AddHttpClient<AssignmentsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Assignments"]!);
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();
app.MigrateDatabase<EmployeesDbContext>(EmployeesDbContext.Seed);
app.UseServiceDefaults(Title);
app.Run();
