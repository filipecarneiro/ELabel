using ELabel.Areas.Admin.Controllers;
using ELabel.Data;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace ELabel.Tests
{
    public class IngredientSearchTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        [Theory]
        [InlineData("300", (ushort)300)]
        [InlineData("e300", (ushort)300)]
        [InlineData("E300", (ushort)300)]
        [InlineData("e 300", (ushort)300)]
        [InlineData("sulphites", null)]
        [InlineData("e", null)]
        [InlineData("-300", null)]
        [InlineData("70000", null)]
        public void E_numbers_are_read_with_or_without_the_prefix(string filterText, ushort? expected)
        {
            Assert.Equal(expected, IngredientController.ParseENumber(filterText));
        }

        [Fact]
        public void Categories_are_found_by_their_display_name()
        {
            Assert.Equal([IngredientCategory.ClarifyingAgent], IngredientController.FindCategoriesNamed("clarifying agents"));
            Assert.Empty(IngredientController.FindCategoriesNamed("clarifying"));
        }

        [Theory]
        [InlineData("", new[] { "Bentonite", "Fish gelatine", "Grapes", "Sulphites" })]
        [InlineData("GELAT", new[] { "Fish gelatine" })]
        [InlineData("Clarifying agents", new[] { "Bentonite", "Fish gelatine" })]
        [InlineData("E220", new[] { "Sulphites" })]
        [InlineData("allergen", new[] { "Fish gelatine", "Sulphites" })]
        [InlineData("custom", new[] { "Bentonite" })]
        public async Task The_list_is_filtered_in_the_database(string filterText, string[] expected)
        {
            await AddAsync("Grapes", IngredientCategory.RawMaterial, null, allergen: false, custom: false);
            await AddAsync("Sulphites", IngredientCategory.Preservative, 220, allergen: true, custom: false);
            await AddAsync("Bentonite", IngredientCategory.ClarifyingAgent, 558, allergen: false, custom: true);
            await AddAsync("Fish gelatine", IngredientCategory.ClarifyingAgent, null, allergen: true, custom: false);

            using ApplicationDbContext context = _database.CreateContext();
            ViewResult view = Assert.IsType<ViewResult>(new IngredientController(context, NullLogger<IngredientController>.Instance).Index(filterText));

            Assert.Equal(expected, Assert.IsAssignableFrom<List<IngredientDto>>(view.Model).Select(ingredient => ingredient.Name));
        }

        private async Task AddAsync(string name, IngredientCategory category, ushort? eNumber, bool allergen, bool custom)
        {
            Ingredient ingredient = await _database.AddIngredientAsync(name, category);

            using ApplicationDbContext context = _database.CreateContext();
            context.Attach(ingredient);
            ingredient.ENumber = eNumber;
            ingredient.Allergen = allergen;
            ingredient.Custom = custom;
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        public void Dispose() => _database.Dispose();
    }
}
