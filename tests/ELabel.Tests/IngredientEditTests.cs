using ELabel.Areas.Admin.Controllers;
using ELabel.Data;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ELabel.Tests
{
    public class IngredientEditTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public async Task A_standard_ingredient_opens_its_details_instead_of_the_form()
        {
            Ingredient standard = await AddStandardAsync("Sulphites");
            using ApplicationDbContext context = _database.CreateContext();

            IActionResult result = await new IngredientController(context, NullLogger<IngredientController>.Instance).WithTempData().Edit(standard.Id);

            RedirectToActionResult redirect = Assert.IsType<RedirectToActionResult>(result);
            Assert.Equal(nameof(IngredientController.Details), redirect.ActionName);
        }

        [Fact]
        public async Task A_posted_edit_of_a_standard_ingredient_changes_nothing_even_when_it_claims_to_be_custom()
        {
            Ingredient standard = await AddStandardAsync("Sulphites");
            using (ApplicationDbContext context = _database.CreateContext())
            {
                IngredientDto posted = new() { Id = standard.Id, Name = "Sulfites", Category = standard.Category, Allergen = false, Custom = true, LocalizableStrings = new LocalizableStrings { Portuguese = "sulfitos da casa" } };

                await new IngredientController(context, NullLogger<IngredientController>.Instance).WithTempData().Edit(standard.Id, posted);
            }

            using ApplicationDbContext check = _database.CreateContext();
            Ingredient stored = await check.Ingredient.SingleAsync(i => i.Id == standard.Id, Token);
            Assert.Equal("Sulphites", stored.Name);
            Assert.False(stored.Custom);
            Assert.Null(stored.LocalizableStrings.Portuguese);
        }

        [Fact]
        public async Task A_custom_ingredient_is_still_edited()
        {
            Ingredient custom = await _database.AddIngredientAsync("Old vine grapes", IngredientCategory.RawMaterial);
            using (ApplicationDbContext context = _database.CreateContext())
            {
                IngredientDto posted = new() { Id = custom.Id, Name = "Old vine grapes", Category = IngredientCategory.RawMaterial, Allergen = false, Custom = false, LocalizableStrings = new LocalizableStrings { Portuguese = "uvas de vinhas velhas" } };

                await new IngredientController(context, NullLogger<IngredientController>.Instance).WithTempData().Edit(custom.Id, posted);
            }

            using ApplicationDbContext check = _database.CreateContext();
            Ingredient stored = await check.Ingredient.SingleAsync(i => i.Id == custom.Id, Token);
            Assert.Equal("uvas de vinhas velhas", stored.LocalizableStrings.Portuguese);
            Assert.True(stored.Custom);
        }

        private async Task<Ingredient> AddStandardAsync(string name)
        {
            Ingredient ingredient = await _database.AddIngredientAsync(name);
            using ApplicationDbContext context = _database.CreateContext();
            await context.Ingredient.Where(i => i.Id == ingredient.Id).ExecuteUpdateAsync(s => s.SetProperty(i => i.Custom, false), Token);
            return ingredient;
        }

        public void Dispose() => _database.Dispose();
    }
}
