using ELabel.Models;
using Microsoft.EntityFrameworkCore;

namespace ELabel.Data
{
    public sealed record ProductTitle(Guid Id, string Title);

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

        public static async Task<List<ProductTitle>> FindProductsUsingIngredientAsync(this ApplicationDbContext context, Guid ingredientId, CancellationToken cancellationToken = default)
        {
            var products = await context.ProductIngredient
                                        .Where(pi => pi.IngredientId == ingredientId)
                                        .Select(pi => new { pi.Product!.Id, Title = pi.Product.Name + (pi.Product.WineInformation.Vintage == null ? "" : " " + pi.Product.WineInformation.Vintage) })
                                        .OrderBy(product => product.Title)
                                        .ToListAsync(cancellationToken);

            return products.ConvertAll(product => new ProductTitle(product.Id, product.Title));
        }
    }
}
