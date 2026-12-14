using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ProjectManager.Web.Validation;

/// <summary>
/// Власний атрибут валідації: дата не може бути в майбутньому.
/// Працює на сервері (IsValid) і в браузері (IClientModelValidator → data-val-notinfuture,
/// клієнтський адаптер у wwwroot/js/validation-adapters.js).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class NotInFutureAttribute : ValidationAttribute, IClientModelValidator
{
    public NotInFutureAttribute() : base("Поле «{0}» не може містити дату з майбутнього.")
    {
    }

    public override bool IsValid(object? value) => value switch
    {
        null => true,
        DateTime d => d.Date <= DateTime.Today,
        DateOnly d => d <= DateOnly.FromDateTime(DateTime.Today),
        _ => false
    };

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-notinfuture", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}
