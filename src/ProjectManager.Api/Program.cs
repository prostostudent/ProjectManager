using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using ProjectManager.Api.Data;
using ProjectManager.Api.Repositories;

var builder = WebApplication.CreateBuilder(args);

// ---------- БД (EF Core + SQLite) ----------
var dbFile = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "projectmanager-api.db");
Directory.CreateDirectory(Path.GetDirectoryName(dbFile)!);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!.Replace("{DbPath}", dbFile);
builder.Services.AddDbContext<ApiDbContext>(options => options.UseSqlite(connectionString));

// ---------- Патерн Repository: реєстрація в DI (Scoped — один екземпляр на HTTP-запит) ----------
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();

// ---------- Web API ----------
builder.Services
    .AddControllers()
    // enum-и передаються рядками ("InProgress"), а не числами
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    // узгодження вмісту (content negotiation): Accept: application/xml → відповідь у XML
    .AddXmlSerializerFormatters()
    // [ApiController] автоматично повертає 400 з ValidationProblemDetails; заголовок — українською
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = context =>
    {
        var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateValidationProblemDetails(context.HttpContext, context.ModelState,
            StatusCodes.Status400BadRequest, title: "Дані не пройшли перевірку.");
        return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json", "application/problem+xml" } };
    });
builder.Services.AddProblemDetails();

// ---------- Swagger (OpenAPI-опис + Swagger UI) ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ProjectManager API",
        Version = "v1",
        Description = "Web API «Менеджер проєктів» (ЛР5): співробітники, проєкти та призначення співробітників " +
                      "до проєктів (зв'язок багато-до-багатьох). Доступ до даних — через патерн Repository."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml"));
    options.SupportNonNullableReferenceTypes();
    // Порядок розділів у Swagger UI: співробітники → проєкти → призначення.
    string[] order = ["Employees", "Projects", "ProjectAssignments"];
    options.OrderActionsBy(d => $"{Array.IndexOf(order, d.ActionDescriptor.RouteValues["controller"])}_{d.RelativePath}");
});

var app = builder.Build();

// ---------- Міграції та демонстраційні дані ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApiDbContext>();
    db.Database.Migrate();
    DbSeeder.Initialize(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();                       // /swagger/v1/swagger.json
    app.UseSwaggerUI(options =>             // /swagger
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ProjectManager API v1");
        options.DocumentTitle = "ProjectManager API — Swagger UI";
    });
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}
else
{
    app.UseExceptionHandler(); // необроблені винятки → ProblemDetails (500)
}

app.UseStatusCodePages();       // порожні відповіді 4xx/5xx → ProblemDetails
app.MapControllers();

app.Run();
