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
            ProductExcelDto row = Row("RED-24", WineCategory.Wine);

            Assert.Empty(ProductController.ValidateImportedProducts([row]));
        }

        [Fact]
        public void Rows_breaking_the_form_rules_are_reported_with_their_excel_row()
        {
            ProductExcelDto good = Row("RED-24", WineCategory.Wine);
            ProductExcelDto volume = Row("RED-25", WineCategory.Wine);
            volume.Name = "Magnum";
            volume.Volume = 750;
            ProductExcelDto sku = Row("red 25", WineCategory.Wine);
            sku.Name = "Lower";
            ProductExcelDto vintage = Row("RED-26", WineCategory.Wine);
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
            ProductExcelDto row = Row("RED-24", WineCategory.Wine);
            row.Name = " ";

            Assert.Equal(["Row 2 (' '): The name is required."], ProductController.ValidateImportedProducts([row]));
        }

        [Fact]
        public void An_old_excel_file_gives_its_type_column_to_the_rows_without_a_category()
        {
            List<ProductExcelDto> products = [Row("OLD-WHITE"), Row("OLD-SPARKLING"), Row("NEW", WineCategory.QualitySparklingWine), Row("UNTYPED")];
            List<IDictionary<string, object?>> cells =
            [
                new Dictionary<string, object?> { ["Type"] = "White" },
                new Dictionary<string, object?> { ["Type"] = "sparkling" },
                new Dictionary<string, object?> { ["Type"] = "Red" },
                new Dictionary<string, object?> { ["Type"] = null },
            ];

            List<string> errors = ProductController.ApplyLegacyWineTypes(products, cells);

            Assert.Empty(errors);
            Assert.Equal((WineCategory.Wine, WineColour.White), (products[0].WineInformation.Category!.Value, products[0].WineInformation.Colour!.Value));
            Assert.Equal(WineCategory.SparklingWine, products[1].WineInformation.Category);
            Assert.Null(products[1].WineInformation.Colour);
            Assert.Equal(WineCategory.QualitySparklingWine, products[2].WineInformation.Category);
            Assert.Null(products[2].WineInformation.Colour);
            Assert.Null(products[3].WineInformation.Category);
        }

        [Fact]
        public void An_old_type_the_app_never_had_is_reported_with_its_row()
        {
            List<string> errors = ProductController.ApplyLegacyWineTypes([Row("ODD")], [new Dictionary<string, object?> { ["Type"] = "Purple" }]);

            Assert.Equal("Row 2 ('Row'): the type 'Purple' is not one of White, Red, Rose, Sparkling, Fortified, Orange.", Assert.Single(errors));
        }

        private static ProductExcelDto Row(string? sku, WineCategory? category = null)
        {
            Product product = TestDatabase.WithParticulars(TestDatabase.NewProduct("Row", 2025, sku));
            product.WineInformation.Category = category;

            return new ProductExcelDto
            {
                Id = product.Id,
                Name = product.Name,
                Volume = product.Volume,
                WineInformation = product.WineInformation,
                PackagingGases = product.PackagingGases,
                NutritionInformation = product.NutritionInformation,
                ResponsibleConsumption = product.ResponsibleConsumption,
                Certifications = product.Certifications,
                FoodBusinessOperator = product.FoodBusinessOperator,
                PackagingOperator = product.PackagingOperator,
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
