using ELabel.Models;
using Microsoft.EntityFrameworkCore;

namespace ELabel.Data
{
    public static class IngredientLookup
    {
        /// <summary>
        /// The database keeps one ingredient per name and category.
        /// </summary>
        public static Task<bool> IsIngredientNameInUseAsync(this ApplicationDbContext context, string? name, IngredientCategory category, Guid? exceptIngredientId = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Task.FromResult(false);

            return context.Ingredient.AnyAsync(i => i.Name == name && i.Category == category && i.Id != exceptIngredientId, cancellationToken);
        }

        public static Task<List<string>> FindProductsUsingIngredientAsync(this ApplicationDbContext context, Guid ingredientId, CancellationToken cancellationToken = default)
        {
            return context.ProductIngredient
                          .Where(pi => pi.IngredientId == ingredientId)
                          .Select(pi => pi.Product!.Name + (pi.Product.WineInformation.Vintage == null ? "" : " " + pi.Product.WineInformation.Vintage))
                          .OrderBy(title => title)
                          .ToListAsync(cancellationToken);
        }
    }
}
