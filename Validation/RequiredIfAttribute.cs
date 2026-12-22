using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace ELabel.Validation
{
    /// <summary>
    /// Requires the property while every condition on a sibling property holds, on the server and, through required-fields.js, in the browser.
    /// A condition is "Other" (filled), "Other=Value" or "Other!=Value", with an enum member by name.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public sealed class RequiredIfAttribute(params string[] conditions) : ValidationAttribute("The {0} field is required."), IClientModelValidator
    {
        public IReadOnlyList<RequiredIfCondition> Conditions { get; } = [.. conditions.Select(RequiredIfCondition.Parse)];

        public bool AppliesTo(object? container) => container is not null && Conditions.All(condition => condition.Holds(container));

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (RequiredIfCondition.IsFilled(value) || !AppliesTo(validationContext.ObjectInstance))
                return ValidationResult.Success;

            return new ValidationResult(FormatErrorMessage(validationContext.DisplayName), validationContext.MemberName is string member ? [member] : null);
        }

        public void AddValidation(ClientModelValidationContext context)
        {
            Type container = context.ModelMetadata.ContainerType
                ?? throw new InvalidOperationException($"{nameof(RequiredIfAttribute)} needs a property of a model.");

            context.Attributes.TryAdd("data-val", "true");
            context.Attributes.TryAdd("data-val-requiredif", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
            context.Attributes.TryAdd("data-val-requiredif-conditions", JsonSerializer.Serialize(Conditions.Select(condition => condition.ForBrowser(container))));
        }
    }

    public enum RequiredIfOperator
    {
        Filled,
        Equals,
        NotEquals,
    }

    public sealed record RequiredIfCondition(string Property, RequiredIfOperator Operator, string? Value)
    {
        public static RequiredIfCondition Parse(string condition)
        {
            int notEquals = condition.IndexOf("!=", StringComparison.Ordinal);
            if (notEquals > 0)
                return new(condition[..notEquals].Trim(), RequiredIfOperator.NotEquals, condition[(notEquals + 2)..].Trim());

            int equals = condition.IndexOf('=');
            return equals > 0
                ? new(condition[..equals].Trim(), RequiredIfOperator.Equals, condition[(equals + 1)..].Trim())
                : new(condition.Trim(), RequiredIfOperator.Filled, null);
        }

        public static bool IsFilled(object? value) => value is string text ? !string.IsNullOrWhiteSpace(text) : value is not null;

        public bool Holds(object container)
        {
            object? value = PropertyOf(container.GetType()).GetValue(container);
            return Operator switch
            {
                RequiredIfOperator.Filled => IsFilled(value),
                RequiredIfOperator.Equals => Matches(value),
                _ => !Matches(value),
            };
        }

        /// <summary>The condition as the browser reads its controls: an enum select holds the member's number, a switch "true" or "false".</summary>
        public object ForBrowser(Type container)
        {
            Type type = Nullable.GetUnderlyingType(PropertyOf(container).PropertyType) ?? PropertyOf(container).PropertyType;
            string? value = Value is null ? null
                : type.IsEnum ? Convert.ToInt64(Enum.Parse(type, Value), CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)
                : type == typeof(bool) ? bool.Parse(Value).ToString().ToLowerInvariant()
                : Value;

            return new { property = Property, @operator = Operator.ToString().ToLowerInvariant(), value };
        }

        private bool Matches(object? value) =>
            value is not null && string.Equals(Convert.ToString(value, CultureInfo.InvariantCulture), Value, StringComparison.OrdinalIgnoreCase);

        private PropertyInfo PropertyOf(Type container) =>
            container.GetProperty(Property) ?? throw new InvalidOperationException($"{container.Name} has no property {Property} for a required-if condition.");
    }
}
