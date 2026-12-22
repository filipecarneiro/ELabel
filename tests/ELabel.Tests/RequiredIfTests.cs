using ELabel.Models;
using ELabel.Validation;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Json;

namespace ELabel.Tests
{
    public class RequiredIfTests
    {
        [Theory]
        [InlineData("Role!=None", "Role", RequiredIfOperator.NotEquals, "None")]
        [InlineData("Role = Importer", "Role", RequiredIfOperator.Equals, "Importer")]
        [InlineData("BottlerName", "BottlerName", RequiredIfOperator.Filled, null)]
        public void A_condition_names_a_sibling_an_operator_and_a_value(string text, string property, RequiredIfOperator @operator, string? value)
        {
            Assert.Equal(new RequiredIfCondition(property, @operator, value), RequiredIfCondition.Parse(text));
        }

        public static TheoryData<string, string> Conditions()
        {
            TheoryData<string, string> data = [];
            foreach (PropertyInfo property in typeof(Product).Assembly.GetTypes().SelectMany(type => type.GetProperties()))
                if (property.GetCustomAttribute<RequiredIfAttribute>() is RequiredIfAttribute attribute)
                    foreach (RequiredIfCondition condition in attribute.Conditions)
                        data.Add($"{property.DeclaringType!.Name}.{property.Name}", condition.Property);
            return data;
        }

        [Theory]
        [MemberData(nameof(Conditions))]
        public void Every_condition_names_a_sibling_and_a_value_it_can_hold(string field, string property)
        {
            Type container = typeof(Product).Assembly.GetTypes().Single(type => type.Name == field.Split('.')[0] && type.GetProperty(field.Split('.')[1]) is not null);
            RequiredIfCondition condition = container.GetProperty(field.Split('.')[1])!.GetCustomAttribute<RequiredIfAttribute>()!.Conditions.Single(c => c.Property == property);

            condition.ForBrowser(container);
            condition.Holds(Activator.CreateInstance(container)!);
        }

        [Fact]
        public void The_browser_reads_an_enum_by_its_number_and_a_switch_in_lower_case()
        {
            RequiredIfAttribute own = typeof(PackagingOperator).GetProperty(nameof(PackagingOperator.Address))!.GetCustomAttribute<RequiredIfAttribute>()!;

            Assert.Equal("""[{"property":"Role","operator":"notequals","value":"0"},{"property":"SameAsOperator","operator":"equals","value":"false"}]""",
                JsonSerializer.Serialize(own.Conditions.Select(condition => condition.ForBrowser(typeof(PackagingOperator)))));
        }

        [Fact]
        public void A_hidden_bottler_left_behind_by_another_type_needs_no_address()
        {
            FoodBusinessOperator bottler = new() { Type = FoodBusinessOperatorType.Bottler, BottlerName = "Engarrafadora" };

            Assert.True(Validator.TryValidateObject(bottler, new ValidationContext(bottler), [], validateAllProperties: true));
        }

        [Fact]
        public void A_de_alcoholised_wine_needs_its_category_and_its_alcohol()
        {
            WineInformation wine = new() { Dealcoholisation = Dealcoholisation.Dealcoholised };

            List<ValidationResult> results = [];
            Validator.TryValidateObject(wine, new ValidationContext(wine), results, validateAllProperties: true);

            Assert.Equal([nameof(WineInformation.Category), nameof(WineInformation.Alcohol)], results.SelectMany(result => result.MemberNames));
        }
    }
}
