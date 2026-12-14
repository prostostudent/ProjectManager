using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;

namespace ProjectManager.BuildingBlocks;

/// <summary>Однакові для всіх мікросервісів налаштування (щоб не дублювати код у кожному Program.cs).</summary>
public static class ServiceDefaults
{
    /// <summary>Controllers + JSON + ProblemDetails + Swagger + health checks.</summary>
    public static WebApplicationBuilder AddServiceDefaults(this WebApplicationBuilder builder, string title, string description)
    {
        builder.Services
            .AddControllers()
            .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = context =>
            {
                var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
                var problem = factory.CreateValidationProblemDetails(context.HttpContext, context.ModelState,
                    StatusCodes.Status400BadRequest, title: "Дані не пройшли перевірку.");
                return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
            });

        builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
            ctx.ProblemDetails.Extensions["service"] = builder.Environment.ApplicationName);
        builder.Services.AddExceptionHandler<ServiceUnavailableExceptionHandler>();
        builder.Services.AddHealthChecks();

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(o =>
        {
            o.SwaggerDoc("v1", new OpenApiInfo { Title = title, Version = "v1", Description = description });
            var xml = Path.Combine(AppContext.BaseDirectory, $"{builder.Environment.ApplicationName}.xml");
            if (File.Exists(xml)) o.IncludeXmlComments(xml);
            o.SupportNonNullableReferenceTypes();
        });

        return builder;
    }

    /// <summary>Шлях до файлу SQLite у каталозі App_Data сервісу.</summary>
    public static string SqliteConnectionString(this WebApplicationBuilder builder, string fileName)
    {
        var path = Path.Combine(builder.Environment.ContentRootPath, "App_Data", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return $"Data Source={path}";
    }

    /// <summary>Застосування міграцій і початкове наповнення БД сервісу.</summary>
    public static void MigrateDatabase<TContext>(this WebApplication app, Action<TContext>? seed = null) where TContext : DbContext
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        db.Database.Migrate();
        seed?.Invoke(db);
    }

    /// <summary>Конвеєр обробки запитів мікросервісу.</summary>
    public static WebApplication UseServiceDefaults(this WebApplication app, string title)
    {
        // Запити приходять через API Gateway: адреси (Location тощо) формуються з X-Forwarded-Host шлюзу,
        // а не з внутрішньої адреси сервісу. За замовчуванням довіряються лише проксі на localhost.
        app.UseForwardedHeaders(new ForwardedHeadersOptions
        {
            ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost
        });
        app.UseExceptionHandler();   // ServiceUnavailableException → 503, інші → 500 (ProblemDetails)
        app.UseStatusCodePages();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(o =>
            {
                o.SwaggerEndpoint("/swagger/v1/swagger.json", title);
                o.DocumentTitle = title;
            });
            app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
        }

        app.MapControllers();
        app.MapHealthChecks("/health"); // перевірка стану для шлюзу
        return app;
    }
}

/// <summary>Перетворює <see cref="ServiceUnavailableException"/> на 503 Service Unavailable.</summary>
internal sealed class ServiceUnavailableExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        if (exception is not ServiceUnavailableException unavailable) return false;

        httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Залежний сервіс недоступний",
                Detail = unavailable.Message
            }
        });
    }
}
