using Yarp.ReverseProxy;
using Yarp.ReverseProxy.Model;

// ЛР6. API Gateway — єдина зовнішня точка доступу до мікросервісів.
// Шлюз лише маршрутизує запити (YARP), бізнес-логіки в ньому немає.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy")); // маршрути й адреси — у appsettings.json

var app = builder.Build();

// Swagger UI шлюзу показує документи всіх сервісів; самі swagger.json проксіюються з сервісів,
// тому «Try it out» відправляє запити через шлюз.
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/swagger/employees/v1/swagger.json", "Employees Service");
    o.SwaggerEndpoint("/swagger/projects/v1/swagger.json", "Projects Service");
    o.SwaggerEndpoint("/swagger/assignments/v1/swagger.json", "Assignments Service");
    o.DocumentTitle = "Project Manager — API Gateway";
});

app.MapGet("/", () => Results.Redirect("/swagger"));

// Стан сервісів за результатами активних перевірок YARP (запит GET /health до кожного сервісу кожні 10 с).
app.MapGet("/health", (IProxyStateLookup proxy) =>
{
    var services = proxy.GetClusters()
        .SelectMany(cluster => cluster.Destinations.Values.Select(d => new
        {
            service = cluster.ClusterId,
            address = d.Model.Config.Address,
            health = d.Health.Active.ToString()
        }))
        .OrderBy(s => s.service)
        .ToList();

    var allHealthy = services.All(s => s.health == nameof(DestinationHealth.Healthy));
    return Results.Json(new { status = allHealthy ? "Healthy" : "Degraded", services },
        statusCode: allHealthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
});

app.MapReverseProxy();
app.Run();
