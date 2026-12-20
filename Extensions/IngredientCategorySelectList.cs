using ELabel.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ELabel.Extensions
{
    public static class IngredientCategorySelectList
    {
        /// <summary>
        /// The categories a user may choose: every current one, plus a retired one only when the ingredient already has it.
        /// </summary>
        public static IEnumerable<SelectListItem> GetIngredientCategorySelectList(this IHtmlHelper html, IngredientCategory? current)
        {
            return html.GetEnumSelectList<IngredientCategory>()
                       .Where(item => IsOffered(Enum.Parse<IngredientCategory>(item.Value), current));
        }

        internal static bool IsOffered(IngredientCategory category, IngredientCategory? current)
        {
            return !IngredientCategories.Retired.Contains(category) || category == current;
        }
    }
}
