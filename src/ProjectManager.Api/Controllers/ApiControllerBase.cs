using Microsoft.AspNetCore.Mvc;

namespace ProjectManager.Api.Controllers;

/// <summary>
/// Базовий клас контролерів API: [ApiController] вмикає автоматичну перевірку моделі
/// (400 + ValidationProblemDetails) та прив'язку тіла запиту з JSON/XML.
/// Помилки повертаються у форматі ProblemDetails (RFC 9457).
/// </summary>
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
