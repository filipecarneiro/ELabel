using ELabel.Localization;
using ELabel.Models;
using ELabel.ViewModels;

namespace ELabel.Tests
{
    public class IngredientListTextTests
    {
        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        [Theory]
        [InlineData("Sulphites", "Sulfitos da casa", "pt", "sulfitos")]
        [InlineData("Sulphites", null, "pt", "sulfitos")]
        [InlineData("Old vine grapes", "Uvas de vinhas velhas", "pt", "Uvas de vinhas velhas")]
        [InlineData("Old vine grapes", null, "pt", "Old vine grapes")]
        public void The_label_names_an_ingredient_by_the_glossary_then_its_translation_then_its_name(string name, string? portuguese, string language, string expected)
        {
            IngredientDto ingredient = new()
            {
                Id = Guid.NewGuid(),
                Name = name,
                Category = IngredientCategory.RawMaterial,
                Allergen = false,
                Custom = false,
                LocalizableStrings = new LocalizableStrings { Portuguese = portuguese },
            };
            ProductIngredientDto productIngredient = new() { Id = Guid.NewGuid(), ProductId = Guid.NewGuid(), IngredientId = ingredient.Id, Order = 1, Ingredient = ingredient };

            IReadOnlyList<IngredientListGroup> groups = IngredientListText.Compose([productIngredient], IngredientListForCategoryFormat.Parentheses, Embedded, text => text, language);

            Assert.Equal(expected, Assert.Single(Assert.Single(groups).Ingredients).Text);
        }
    }
}
