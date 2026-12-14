using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ProjectManager.BuildingBlocks;

/// <summary>Базовий контролер мікросервісу: [ApiController] + помилки у форматі ProblemDetails.</summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult NotFoundProblem(string detail) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Ресурс не знайдено", detail: detail);

    protected ObjectResult ConflictProblem(string detail) =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "Конфлікт даних", detail: detail);

    protected ActionResult FieldError(string field, string message)
    {
        ModelState.AddModelError(field, message);
        return ValidationProblem(ModelState);
    }
}

/// <summary>Залежний мікросервіс недоступний — перетворюється на відповідь 503.</summary>
public class ServiceUnavailableException(string serviceName, Exception? inner = null)
    : Exception($"Сервіс «{serviceName}» тимчасово недоступний.", inner)
{
    public string ServiceName { get; } = serviceName;
}

/// <summary>Дата без часу та часової зони.</summary>
public static class DateExtensions
{
    public static DateTime AsDate(this DateTime value) => DateTime.SpecifyKind(value.Date, DateTimeKind.Unspecified);
}
