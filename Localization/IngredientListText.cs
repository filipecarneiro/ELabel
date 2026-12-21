using ELabel.Extensions;
using ELabel.Models;
using ELabel.ViewModels;

namespace ELabel.Localization
{
    /// <summary>An ingredient as the list writes it; an allergen is emphasised.</summary>
    public sealed record IngredientListItem(string Text, bool Allergen);

    /// <summary>Consecutive ingredients of one category, introduced by its name unless the category is raw material or other.</summary>
    public sealed record IngredientListGroup(string? Category, IReadOnlyList<IngredientListItem> Ingredients);

    /// <summary>
    /// The list of ingredients in the wording and order the page and the PDF share.
    /// </summary>
    public static class IngredientListText
    {
        /// <summary>What opens, separates and closes the ingredients of a category.</summary>
        public static (string Start, string Separator, string End) Delimiters(IngredientListForCategoryFormat format, string language) => format switch
        {
            IngredientListForCategoryFormat.Colon => (Punctuation.Colon(language), ", ", ""),
            IngredientListForCategoryFormat.ENumber => (" ", " ", ""),
            _ => (" (", ", ", ")"),
        };

        /// <param name="localize">The SharedResource translation, for names the glossary and the database lack.</param>
        public static IReadOnlyList<IngredientListGroup> Compose(IEnumerable<ProductIngredientDto> productIngredients, IngredientListForCategoryFormat format, IGlossary glossary, Func<string, string> localize, string language) =>
            productIngredients.GroupBy(pi => pi.Ingredient?.Category)
                              .Select(group => new
                              {
                                  Category = group.Key,
                                  MinOrder = group.Min(pi => pi.Order),
                                  Ingredients = group.OrderBy(pi => pi.Order).Select(pi => pi.Ingredient).OfType<IngredientDto>().ToList(),
                              })
                              .OrderBy(group => group.MinOrder)
                              .Select(group => new IngredientListGroup(
                                  CategoryName(group.Category, glossary, localize, language),
                                  group.Ingredients.Select(ingredient => new IngredientListItem(IngredientName(ingredient, format, glossary, localize, language), ingredient.Allergen)).ToList()))
                              .ToList();

        private static string? CategoryName(IngredientCategory? category, IGlossary glossary, Func<string, string> localize, string language)
        {
            if (category is null or IngredientCategory.RawMaterial or IngredientCategory.Other)
                return null;

            // The display name keys the glossary, which holds the official wording; a retired category is only in SharedResource.resx.
            string name = EnumHelper.GetDisplayName(category) ?? "";
            return glossary.FindOfficial(name, language) ?? localize(name);
        }

        private static string IngredientName(IngredientDto ingredient, IngredientListForCategoryFormat format, IGlossary glossary, Func<string, string> localize, string language)
        {
            if (format == IngredientListForCategoryFormat.ENumber && ingredient.ENumber != null)
                return $"E{ingredient.ENumber}";

            // The law's name wins over the producer's translation; the database and then the resx name every other ingredient.
            string? name = IngredientNames.FindIngredientName(glossary, ingredient.Name, language)
                           ?? ingredient.LocalizableStrings.GetLocalized(language);

            return string.IsNullOrEmpty(name) ? localize(ingredient.Name) : name;
        }
    }
}
