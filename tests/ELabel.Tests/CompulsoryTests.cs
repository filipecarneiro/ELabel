using ELabel.Areas.Admin.Controllers;
using ELabel.Data;
using ELabel.Mappings;
using ELabel.Models;
using ELabel.Validation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ELabel.Tests
{
    public class CompulsoryTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        [Theory]
        [InlineData(null, false)]
        [InlineData(" ", false)]
        [InlineData(FoodBusinessOperatorType.None, false)]
        [InlineData(FoodBusinessOperatorType.Bottler, true)]
        [InlineData(0f, true)]
        [InlineData("Baião", true)]
        public void A_compulsory_value_is_filled_and_an_enum_is_not_its_zero_member(object? value, bool valid)
        {
            Assert.Equal(valid, new CompulsoryAttribute().IsValid(value));
        }

        [Fact]
        public void An_imported_row_without_its_particulars_lists_each_of_them()
        {
            Product product = TestDatabase.NewProduct("Incompleto", 2025, "INCOMPLETE-25");

            List<string> errors = ProductController.ValidateImportedProducts([product.ToExcelDto()]);

            Assert.Equal(5, errors.Count);
            Assert.All(errors, error => Assert.StartsWith("Row 2 ('Incompleto'): ", error));
            Assert.Contains(errors, error => error.EndsWith(Product.VolumeRequiredMessage, StringComparison.Ordinal));
        }

        [Theory]
        [InlineData("WineCategory")]
        [InlineData("WineAlcohol")]
        [InlineData("FBOAddress")]
        [InlineData("Volume")]
        public void A_compulsory_particular_keeps_its_column_nullable_so_products_stored_before_still_load(string column)
        {
            using ApplicationDbContext context = _database.CreateContext();
            ITable table = context.Model.GetRelationalModel().Tables.Single(table => table.Name == "Product");

            Assert.True(table.FindColumn(column)!.IsNullable);
        }

        public void Dispose() => _database.Dispose();
    }
}
