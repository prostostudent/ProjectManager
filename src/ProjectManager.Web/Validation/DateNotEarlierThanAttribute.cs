using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ProjectManager.Web.Validation;

/// <summary>
/// Власний атрибут валідації: дата не може бути раніше за дату з іншої властивості моделі
/// (наприклад, «Дата завершення» ≥ «Дата початку»). Підтримує клієнтську валідацію.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class DateNotEarlierThanAttribute : ValidationAttribute, IClientModelValidator
{
    public string OtherProperty { get; }

    public DateNotEarlierThanAttribute(string otherProperty)
        : base("Поле «{0}» не може бути раніше, ніж «{1}».")
    {
        OtherProperty = otherProperty;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not DateTime current) return ValidationResult.Success;

        var otherProp = validationContext.ObjectType.GetProperty(OtherProperty);
        if (otherProp is null)
            return new ValidationResult($"Невідома властивість {OtherProperty}.");

        if (otherProp.GetValue(validationContext.ObjectInstance) is DateTime other && current.Date < other.Date)
        {
            var otherName = otherProp.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? OtherProperty;
            return new ValidationResult(
                string.Format(ErrorMessageString, validationContext.DisplayName, otherName),
                [validationContext.MemberName!]);
        }

        return ValidationResult.Success;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        var otherName = context.ModelMetadata.ContainerType?.GetProperty(OtherProperty)
            ?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? OtherProperty;

        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-datenotearlier",
            string.Format(ErrorMessageString, context.ModelMetadata.GetDisplayName(), otherName));
        context.Attributes.TryAdd("data-val-datenotearlier-other", "*." + OtherProperty);
    }
}
