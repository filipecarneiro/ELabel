using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace ELabel.Validation
{
    /// <summary>
    /// Requires a value on save, and for an enum a member other than its zero one, such as None.
    /// Unlike <see cref="RequiredAttribute"/>, EF Core ignores it, so the column stays nullable and rows stored before the rule keep loading.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public sealed class CompulsoryAttribute() : ValidationAttribute("The {0} field is required."), IClientModelValidator
    {
        public override bool IsValid(object? value) =>
            RequiredIfCondition.IsFilled(value) && !(value is Enum member && Convert.ToInt64(member, CultureInfo.InvariantCulture) == 0);

        public void AddValidation(ClientModelValidationContext context)
        {
            context.Attributes.TryAdd("data-val", "true");
            context.Attributes.TryAdd("data-val-compulsory", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
            if (context.ModelMetadata.IsEnum)
                context.Attributes.TryAdd("data-val-compulsory-none", "0");
        }
    }
}
