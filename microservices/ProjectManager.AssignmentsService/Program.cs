using Microsoft.EntityFrameworkCore;
using ProjectManager.AssignmentsService.Clients;
using ProjectManager.AssignmentsService.Data;
using ProjectManager.AssignmentsService.Repositories;
using ProjectManager.BuildingBlocks;

// ЛР6. Мікросервіс «Призначення»: власна БД, Repository, Swagger;
// перевіряє співробітників і проєкти HTTP-запитами до інших сервісів.
const string Title = "Assignments Service";

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults(Title, "Мікросервіс призначень співробітників до проєктів (ЛР6). Власна БД assignments.db.");

builder.Services.AddDbContext<AssignmentsDbContext>(o => o.UseSqlite(builder.SqliteConnectionString("assignments.db")));
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();

// Типізовані клієнти через IHttpClientFactory; адреси сервісів — у appsettings.json.
builder.Services.AddHttpClient<EmployeesClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Employees"]!);
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHttpClient<ProjectsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Projects"]!);
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();
app.MigrateDatabase<AssignmentsDbContext>(AssignmentsDbContext.Seed);
app.UseServiceDefaults(Title);
app.Run();
