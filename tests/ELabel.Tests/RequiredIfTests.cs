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
        [InlineData("Role!=None", "Role", RequiredIfOperator.NotEquals, new[] { "None" })]
        [InlineData("Role = Importer", "Role", RequiredIfOperator.Equals, new[] { "Importer" })]
        [InlineData("Category=Wine| SparklingWine", "Category", RequiredIfOperator.Equals, new[] { "Wine", "SparklingWine" })]
        [InlineData("BottlerName", "BottlerName", RequiredIfOperator.Filled, new string[0])]
        public void A_condition_names_a_sibling_an_operator_and_its_values(string text, string property, RequiredIfOperator @operator, string[] values)
        {
            RequiredIfCondition condition = RequiredIfCondition.Parse(text);

            Assert.Equal((property, @operator), (condition.Property, condition.Operator));
            Assert.Equal(values, condition.Values);
        }

        [Fact]
        public void Or_starts_another_group_of_conditions()
        {
            RequiredIfAttribute attribute = new("A=1", "B", RequiredIfAttribute.Or, "C!=2");

            Assert.Equal([2, 1], attribute.Groups.Select(group => group.Count));
            Assert.Throws<ArgumentException>(() => new RequiredIfAttribute("A", RequiredIfAttribute.Or));
        }

        public static TheoryData<string, string> Conditions()
        {
            HashSet<(string Field, string Property)> pairs = [];
            foreach (PropertyInfo property in typeof(Product).Assembly.GetTypes().SelectMany(type => type.GetProperties()))
                if (property.GetCustomAttribute<RequiredIfAttribute>() is RequiredIfAttribute attribute)
                    foreach (RequiredIfCondition condition in attribute.Conditions)
                        pairs.Add(($"{property.DeclaringType!.Name}.{property.Name}", condition.Property));

            TheoryData<string, string> data = [];
            foreach ((string field, string property) in pairs)
                data.Add(field, property);
            return data;
        }

        [Theory]
        [MemberData(nameof(Conditions))]
        public void Every_condition_names_a_sibling_and_a_value_it_can_hold(string field, string property)
        {
            Type container = typeof(Product).Assembly.GetTypes().Single(type => type.Name == field.Split('.')[0] && type.GetProperty(field.Split('.')[1]) is not null);
            foreach (RequiredIfCondition condition in container.GetProperty(field.Split('.')[1])!.GetCustomAttribute<RequiredIfAttribute>()!.Conditions.Where(c => c.Property == property))
            {
                condition.ForBrowser(container);
                condition.Holds(Activator.CreateInstance(container)!);
            }
        }

        [Fact]
        public void The_browser_reads_an_enum_by_its_number_and_a_switch_in_lower_case()
        {
            RequiredIfAttribute own = typeof(PackagingOperator).GetProperty(nameof(PackagingOperator.Address))!.GetCustomAttribute<RequiredIfAttribute>()!;

            Assert.Equal("""[{"property":"Role","operator":"notequals","values":["0"]},{"property":"SameAsOperator","operator":"equals","values":["false"]}]""",
                JsonSerializer.Serialize(own.Conditions.Select(condition => condition.ForBrowser(typeof(PackagingOperator)))));
        }

        [Fact]
        public void A_hidden_bottler_left_behind_by_another_type_needs_no_address()
        {
            FoodBusinessOperator bottler = new() { Type = FoodBusinessOperatorType.Bottler, Address = "Baião", BottlerName = "Engarrafadora" };

            Assert.True(Validator.TryValidateObject(bottler, new ValidationContext(bottler), [], validateAllProperties: true));
        }

        [Theory]
        [InlineData(WineCategory.Wine, false, true)]
        [InlineData(WineCategory.Wine, true, false)]
        [InlineData(WineCategory.AeratedSparklingWine, false, true)]
        [InlineData(WineCategory.SemiSparklingWine, false, false)]
        public void A_partially_de_alcoholised_wine_needs_its_zone_where_the_zone_sets_its_minimum(WineCategory category, bool protectedIndication, bool needsZone)
        {
            WineInformation wine = new() { Category = category, Alcohol = 5f, SugarContent = WineSugarContent.Brut, ProtectedIndication = protectedIndication, Dealcoholisation = Dealcoholisation.PartiallyDealcoholised };

            Assert.Equal(needsZone, Errors(wine).Contains(nameof(WineInformation.GrowingZone)));
        }

        [Theory]
        [InlineData(WineCategory.SparklingWine, true)]
        [InlineData(WineCategory.QualityAromaticSparklingWine, true)]
        [InlineData(WineCategory.AeratedSparklingWine, true)]
        [InlineData(WineCategory.SemiSparklingWine, false)]
        [InlineData(WineCategory.Wine, false)]
        public void A_sparkling_wine_needs_its_sugar_content(WineCategory category, bool needsSugar)
        {
            WineInformation wine = new() { Category = category, Alcohol = 12f };

            Assert.Equal(needsSugar, Errors(wine).Contains(nameof(WineInformation.SugarContent)));
        }

        private static List<string> Errors(object model)
        {
            List<ValidationResult> results = [];
            Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
            return [.. results.SelectMany(result => result.MemberNames)];
        }
    }
}
