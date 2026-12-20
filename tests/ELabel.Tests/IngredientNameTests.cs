using ELabel.Areas.Admin.Controllers;
using ELabel.Data;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ELabel.Tests
{
    public class IngredientNameTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public void Names_typed_in_the_admin_and_read_from_excel_are_trimmed()
        {
            Assert.Equal("Grapes", NewDto("  Grapes ").Name);
            Assert.Equal("Grapes", new IngredientExcelDto { Id = Guid.Empty, Name = "\tGrapes ", Category = IngredientCategory.RawMaterial, Allergen = false, Custom = false, LocalizableStrings = new() }.Name);
        }

        [Fact]
        public async Task A_name_that_differs_only_by_spaces_is_a_duplicate()
        {
            await _database.AddIngredientAsync("Grapes", IngredientCategory.RawMaterial);

            using (ApplicationDbContext context = _database.CreateContext())
            {
                IngredientController controller = new(context, NullLogger<IngredientController>.Instance);

                await controller.Create(NewDto("  Grapes "));

                Assert.False(controller.ModelState.IsValid);
            }

            using ApplicationDbContext check = _database.CreateContext();
            Assert.Equal(1, await check.Ingredient.CountAsync(Token));
        }

        private static IngredientDto NewDto(string name) => new()
        {
            Id = Guid.Empty,
            Name = name,
            Category = IngredientCategory.RawMaterial,
            Allergen = false,
            Custom = false,
            LocalizableStrings = new LocalizableStrings()
        };

        public void Dispose() => _database.Dispose();
    }
}
