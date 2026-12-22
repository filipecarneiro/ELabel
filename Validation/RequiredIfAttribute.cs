using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace ELabel.Validation
{
    /// <summary>
    /// Requires the property while every condition of one group holds, on the server and, through required-fields.js, in the browser.
    /// A condition is "Other" (filled), "Other=Value" or "Other!=Value", with an enum member by name and "A|B" for any of several;
    /// <see cref="Or"/> starts another group.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public sealed class RequiredIfAttribute : ValidationAttribute, IClientModelValidator
    {
        public const string Or = "||";

        public RequiredIfAttribute(params string[] conditions) : base("The {0} field is required.")
        {
            List<List<RequiredIfCondition>> groups = [[]];
            foreach (string condition in conditions)
            {
                if (condition == Or)
                    groups.Add([]);
                else
                    groups[^1].Add(RequiredIfCondition.Parse(condition));
            }

            if (groups.Any(group => group.Count == 0))
                throw new ArgumentException("Every group of a required-if needs a condition.", nameof(conditions));

            Groups = groups;
        }

        public IReadOnlyList<IReadOnlyList<RequiredIfCondition>> Groups { get; }

        public IEnumerable<RequiredIfCondition> Conditions => Groups.SelectMany(group => group);

        public bool AppliesTo(object? container) =>
            container is not null && Groups.Any(group => group.All(condition => condition.Holds(container)));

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
            context.Attributes.TryAdd("data-val-requiredif-groups", JsonSerializer.Serialize(Groups.Select(group => group.Select(condition => condition.ForBrowser(container)))));
        }
    }

    public enum RequiredIfOperator
    {
        Filled,
        Equals,
        NotEquals,
    }

    public sealed record RequiredIfCondition(string Property, RequiredIfOperator Operator, IReadOnlyList<string> Values)
    {
        public static RequiredIfCondition Parse(string condition)
        {
            int notEquals = condition.IndexOf("!=", StringComparison.Ordinal);
            if (notEquals > 0)
                return new(condition[..notEquals].Trim(), RequiredIfOperator.NotEquals, ValuesOf(condition[(notEquals + 2)..]));

            int equals = condition.IndexOf('=');
            return equals > 0
                ? new(condition[..equals].Trim(), RequiredIfOperator.Equals, ValuesOf(condition[(equals + 1)..]))
                : new(condition.Trim(), RequiredIfOperator.Filled, []);
        }

        public static bool IsFilled(object? value) => value is string text ? !string.IsNullOrWhiteSpace(text) : value is not null;

        public bool Holds(object container)
        {
            object? value = PropertyOf(container.GetType(), Property).GetValue(container);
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
            Type declared = PropertyOf(container, Property).PropertyType;
            Type type = Nullable.GetUnderlyingType(declared) ?? declared;

            return new { property = Property, @operator = Operator.ToString().ToLowerInvariant(), values = Values.Select(value => BrowserValue(type, value)) };
        }

        private static IReadOnlyList<string> ValuesOf(string text) => [.. text.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];

        private static string BrowserValue(Type type, string value) =>
            type.IsEnum ? Convert.ToInt64(Enum.Parse(type, value), CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)
            : type == typeof(bool) ? bool.Parse(value).ToString().ToLowerInvariant()
            : value;

        private bool Matches(object? value) =>
            value is not null && Values.Contains(Convert.ToString(value, CultureInfo.InvariantCulture), StringComparer.OrdinalIgnoreCase);

        private static PropertyInfo PropertyOf(Type owner, string name) =>
            owner.GetProperty(name) ?? throw new InvalidOperationException($"{owner.Name} has no property {name} for a required-if condition.");
    }
}
