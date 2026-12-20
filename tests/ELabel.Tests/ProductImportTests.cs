using ELabel.Areas.Admin.Controllers;
using ELabel.Models;
using ELabel.ViewModels;

namespace ELabel.Tests
{
    public class ProductImportTests
    {
        [Fact]
        public void Repeated_skus_in_the_file_are_reported_once_each()
        {
            List<ProductExcelDto> rows =
            [
                Row("0849-24"), Row("0849-25"), Row("0849-24"),
                Row("0610-25"), Row("0610-25"), Row("0610-25")
            ];

            Assert.Equal(["0849-24", "0610-25"], ProductController.FindRepeatedSkus(rows));
        }

        [Fact]
        public void Rows_without_sku_are_not_repeats()
        {
            List<ProductExcelDto> rows = [Row(null), Row(""), Row(null), Row("0849-25")];

            Assert.Empty(ProductController.FindRepeatedSkus(rows));
        }

        [Fact]
        public void Unknown_ingredients_are_reported_with_their_product()
        {
            Guid grapes = Guid.NewGuid();
            Guid missing = Guid.NewGuid();
            ProductExcelDto red = Row("RED-24");
            red.Name = "Red";
            red.IngredientIdList = [grapes, missing];
            ProductExcelDto white = Row("WHITE-24");
            white.Name = "White";
            white.IngredientIdList = [grapes];

            List<string> unknown = ProductController.FindUnknownIngredients([red, white, Row(null)], new HashSet<Guid> { grapes });

            Assert.Equal([$"{missing} (in 'Red')"], unknown);
        }

        [Fact]
        public void Rows_whose_ingredients_all_exist_report_nothing()
        {
            Guid grapes = Guid.NewGuid();
            ProductExcelDto red = Row("RED-24");
            red.IngredientIdList = [grapes];

            Assert.Empty(ProductController.FindUnknownIngredients([red], new HashSet<Guid> { grapes }));
        }

        [Fact]
        public void Valid_rows_report_nothing()
        {
            ProductExcelDto row = Row("RED-24");
            row.Volume = 0.75f;

            Assert.Empty(ProductController.ValidateImportedProducts([row]));
        }

        [Fact]
        public void Rows_breaking_the_form_rules_are_reported_with_their_excel_row()
        {
            ProductExcelDto good = Row("RED-24");
            ProductExcelDto volume = Row("RED-25");
            volume.Name = "Magnum";
            volume.Volume = 750;
            ProductExcelDto sku = Row("red 25");
            sku.Name = "Lower";
            ProductExcelDto vintage = Row("RED-26");
            vintage.Name = "Future";
            vintage.WineInformation.Vintage = 3000;

            List<string> errors = ProductController.ValidateImportedProducts([good, volume, sku, vintage]);

            Assert.Equal(3, errors.Count);
            Assert.Equal($"Row 3 ('Magnum'): {Product.VolumeRangeMessage}", errors[0]);
            Assert.StartsWith("Row 4 ('Lower'): Please use only capital letters", errors[1]);
            Assert.StartsWith("Row 5 ('Future'): The field Vintage must be between 1 and 2099", errors[2]);
        }

        [Fact]
        public void A_row_without_a_name_is_reported()
        {
            ProductExcelDto row = Row("RED-24");
            row.Name = " ";

            Assert.Equal(["Row 2 (' '): The name is required."], ProductController.ValidateImportedProducts([row]));
        }

        private static ProductExcelDto Row(string? sku)
        {
            Product product = TestDatabase.NewProduct("Row", 2025, sku);

            return new ProductExcelDto
            {
                Id = product.Id,
                Name = product.Name,
                WineInformation = product.WineInformation,
                PackagingGases = product.PackagingGases,
                NutritionInformation = product.NutritionInformation,
                ResponsibleConsumption = product.ResponsibleConsumption,
                Certifications = product.Certifications,
                FoodBusinessOperator = product.FoodBusinessOperator,
                Logistics = product.Logistics,
                Portability = product.Portability,
                CreatedOn = product.CreatedOn,
                CreatedBy = product.CreatedBy,
                UpdatedOn = product.UpdatedOn,
                UpdatedBy = product.UpdatedBy
            };
        }
    }
}
