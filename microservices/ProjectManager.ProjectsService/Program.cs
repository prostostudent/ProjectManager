using Microsoft.EntityFrameworkCore;
using ProjectManager.BuildingBlocks;
using ProjectManager.ProjectsService.Clients;
using ProjectManager.ProjectsService.Data;
using ProjectManager.ProjectsService.Repositories;

// ЛР6. Мікросервіс «Проєкти»: власна БД, Repository, Swagger.
const string Title = "Projects Service";

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults(Title, "Мікросервіс проєктів (ЛР6). Власна БД projects.db.");

builder.Services.AddDbContext<ProjectsDbContext>(o => o.UseSqlite(builder.SqliteConnectionString("projects.db")));
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();

builder.Services.AddHttpClient<AssignmentsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Assignments"]!);
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();
app.MigrateDatabase<ProjectsDbContext>(ProjectsDbContext.Seed);
app.UseServiceDefaults(Title);
app.Run();
