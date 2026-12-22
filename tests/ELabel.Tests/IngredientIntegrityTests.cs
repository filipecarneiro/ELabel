using ELabel.Areas.Admin.Controllers;
using ELabel.Data;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ELabel.Tests
{
    public class IngredientIntegrityTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Name_is_in_use_only_in_the_same_category_and_by_another_ingredient()
        {
            Ingredient sulphites = await _database.AddIngredientAsync("Sulphites", IngredientCategory.Preservative);

            using ApplicationDbContext context = _database.CreateContext();

            Assert.True(await context.IsIngredientNameInUseAsync("Sulphites", IngredientCategory.Preservative, Guid.NewGuid(), Token));
            Assert.False(await context.IsIngredientNameInUseAsync("Sulphites", IngredientCategory.Antioxidant, Guid.NewGuid(), Token));
            Assert.False(await context.IsIngredientNameInUseAsync("Sulphites", IngredientCategory.Preservative, sulphites.Id, Token));
        }

        [Fact]
        public async Task Products_using_an_ingredient_are_listed_with_their_vintage()
        {
            Ingredient sulphites = await _database.AddIngredientAsync("Sulphites");
            Product singular = await _database.AddProductAsync("Singular", 2025, "0634-25");
            Product liv = await _database.AddProductAsync("LIV");
            await _database.AddProductAsync("Unrelated", 2025, "0610-25");
            await _database.AddToLabelAsync(singular, sulphites);
            await _database.AddToLabelAsync(liv, sulphites);

            using ApplicationDbContext context = _database.CreateContext();

            Assert.Equal([new ProductTitle(liv.Id, "LIV"), new ProductTitle(singular.Id, "Singular 2025")], await context.FindProductsUsingIngredientAsync(sulphites.Id, Token));
        }

        [Fact]
        public async Task Database_refuses_to_delete_an_ingredient_still_on_a_label()
        {
            Ingredient sulphites = await _database.AddIngredientAsync("Sulphites");
            await _database.AddToLabelAsync(await _database.AddProductAsync("Singular", 2025), sulphites);

            using ApplicationDbContext context = _database.CreateContext();
            context.Remove(await context.Ingredient.SingleAsync(Token));

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(Token));
        }

        [Fact]
        public async Task Deleting_a_product_still_removes_its_ingredient_list()
        {
            Ingredient sulphites = await _database.AddIngredientAsync("Sulphites");
            Product singular = await _database.AddProductAsync("Singular", 2025);
            await _database.AddToLabelAsync(singular, sulphites);

            using (ApplicationDbContext context = _database.CreateContext())
            {
                context.Remove(await context.Product.SingleAsync(Token));
                await context.SaveChangesAsync(Token);
            }

            using ApplicationDbContext check = _database.CreateContext();
            Assert.Equal(0, await check.ProductIngredient.CountAsync(Token));
            Assert.Equal(1, await check.Ingredient.CountAsync(Token));
        }

        [Fact]
        public void Repeated_ingredients_ignore_rows_marked_for_deletion()
        {
            Guid grapes = Guid.NewGuid();
            Guid sulphites = Guid.NewGuid();

            List<ProductIngredientDto> rows =
            [
                Row(grapes), Row(sulphites), Row(sulphites, toDelete: true)
            ];

            Assert.Empty(ProductController.FindRepeatedIngredientIds(rows));

            rows.Add(Row(grapes));

            Assert.Equal([grapes], ProductController.FindRepeatedIngredientIds(rows));
        }

        private static ProductIngredientDto Row(Guid ingredientId, bool toDelete = false)
        {
            return new ProductIngredientDto
            {
                Id = Guid.NewGuid(),
                ProductId = Guid.Empty,
                IngredientId = ingredientId,
                Order = 1,
                ToDelete = toDelete
            };
        }

        public void Dispose() => _database.Dispose();
    }
}
