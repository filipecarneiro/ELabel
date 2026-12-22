using ELabel.Areas.Admin.Controllers;
using ELabel.Models;
using ELabel.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace ELabel.Tests
{
    public class NutritionValidationTests
    {
        [Theory]
        [InlineData(1f)]
        [InlineData(100f)]
        [InlineData(125f)]
        [InlineData(1000f)]
        public void Portions_from_a_sip_to_a_litre_are_accepted(float portion)
        {
            Assert.Empty(Validate(new NutritionInformation { PortionVolume = portion }));
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(-5f)]
        [InlineData(1001f)]
        public void Portions_outside_the_range_are_refused_with_a_readable_message(float portion)
        {
            ValidationResult error = Assert.Single(Validate(new NutritionInformation { PortionVolume = portion }));

            Assert.Equal(NutritionInformation.PortionRangeMessage, error.ErrorMessage);
        }

        [Fact]
        public void A_negative_nutrient_is_refused_by_its_name()
        {
            ValidationResult error = Assert.Single(Validate(new NutritionInformation { Salt = -0.01f }));

            Assert.Equal("Salt cannot be negative.", error.ErrorMessage);
        }

        [Fact]
        public void Zero_nutrients_are_accepted()
        {
            Assert.Empty(Validate(new NutritionInformation()));
        }

        [Theory]
        [InlineData(-1f, null)]
        [InlineData(10f, -4.2f)]
        public void Negative_energy_is_refused(float kilocalories, float? kilojoules)
        {
            ValidationResult error = Assert.Single(Validate(new Energy(kilocalories, kilojoules)));

            Assert.EndsWith("cannot be negative.", error.ErrorMessage);
        }

        [Fact]
        public void An_imported_row_with_a_negative_portion_or_nutrient_is_reported()
        {
            ProductExcelDto portion = Row("NEG-PORTION");
            portion.NutritionInformation.PortionVolume = -5f;
            ProductExcelDto energy = Row("NEG-ENERGY");
            energy.NutritionInformation.Energy = new Energy(-910f);

            List<string> errors = ProductController.ValidateImportedProducts([portion, energy]);

            Assert.Equal([$"Row 2 ('Reserva'): {NutritionInformation.PortionRangeMessage}", "Row 3 ('Reserva'): Kilocalories cannot be negative."], errors);
        }

        private static List<ValidationResult> Validate(object model)
        {
            List<ValidationResult> results = [];
            Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
            return results;
        }

        private static ProductExcelDto Row(string sku)
        {
            Product product = TestDatabase.WithParticulars(TestDatabase.NewProduct("Reserva", 2025, sku));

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
