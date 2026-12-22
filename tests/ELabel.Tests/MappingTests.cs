using ELabel.Mappings;
using ELabel.Models;
using ELabel.ViewModels;
using System.Reflection;

namespace ELabel.Tests
{
    public class MappingTests
    {
        [Fact]
        public void Details_carry_every_shared_field_plus_title_and_code()
        {
            Product product = NewFullProduct();

            WineProductDetailsDto dto = product.ToDetailsDto();

            AssertSharedPropertiesMatch(product, dto, minimum: 16);
            Assert.Equal("Alvarinho 2025", dto.Title);
            Assert.Equal("0849-25", dto.Code);
            Assert.Equal([300, 900], dto.Images.Select(image => image.Width));
            Assert.Equal("Sulphites", dto.ProductIngredients[1].Ingredient?.Name);
        }

        [Fact]
        public void Label_carries_every_shared_field_plus_title()
        {
            Product product = NewFullProduct();

            LabelDto dto = product.ToLabelDto();

            AssertSharedPropertiesMatch(product, dto, minimum: 11);
            Assert.Equal("Alvarinho 2025", dto.Title);
            Assert.Equal("Grapes, Sulphites", dto.Ingredients);
        }

        [Fact]
        public void Edit_form_carries_every_shared_field_and_the_ingredient_rows()
        {
            Product product = NewFullProduct();

            WineProductEditDto dto = product.ToEditDto();

            AssertSharedPropertiesMatch(product, dto, minimum: 11);
            Assert.Equal(product.ProductIngredients.Select(pi => pi.Id), dto.ProductIngredients.Select(pi => pi.Id));
        }

        [Fact]
        public void Saving_the_edit_form_changes_only_the_edited_fields()
        {
            Product product = NewFullProduct();
            WineProductEditDto dto = NewFullProduct().ToEditDto();
            dto.Id = product.Id;
            List<Image> images = product.Images.ToList();
            List<ProductIngredient> productIngredients = product.ProductIngredients.ToList();

            dto.ApplyTo(product);

            AssertSharedPropertiesMatch(dto, product, minimum: 11);
            Assert.Equal(1.2f, product.Weight);
            Assert.Equal("creator", product.CreatedBy);
            Assert.Equal(images, product.Images);
            Assert.Equal(productIngredients, product.ProductIngredients);
        }

        [Fact]
        public void New_wine_gets_an_id_and_empty_sections()
        {
            WineProductCreateDto dto = new() { Name = "Loureiro", Volume = 0.75f, WineInformation = new WineInformation { Vintage = 2024 } };

            Product product = dto.ToProduct();

            AssertSharedPropertiesMatch(dto, product, minimum: 3);
            Assert.NotEqual(Guid.Empty, product.Id);
            Assert.Equal(ProductKind.Wine, product.Kind);
            Assert.NotNull(product.NutritionInformation);
            Assert.NotNull(product.Portability);
        }

        [Fact]
        public void Excel_export_carries_the_largest_image_and_the_ingredients_in_order()
        {
            Product product = NewFullProduct();

            ProductExcelDto dto = product.ToExcelDto();

            AssertSharedPropertiesMatch(product, dto, minimum: 16);
            Assert.Equal(product.Images.Single(image => image.Width == 900).DataUrl, dto.ImageDataUrl);
            Assert.Equal(product.ProductIngredients.OrderBy(pi => pi.Order).Select(pi => pi.IngredientId), dto.IngredientIdList);
            Assert.Equal("0849-25", dto.Code);
        }

        [Fact]
        public void Excel_export_of_a_product_without_images_has_no_image()
        {
            Product product = TestDatabase.NewProduct("Avesso");

            Assert.Null(product.ToExcelDto().ImageDataUrl);
        }

        [Fact]
        public void Excel_import_carries_every_shared_field()
        {
            ProductExcelDto dto = NewFullProduct().ToExcelDto();

            Product product = dto.ToProduct();

            AssertSharedPropertiesMatch(dto, product, minimum: 16);
            Assert.Empty(product.Images);
            Assert.Empty(product.ProductIngredients);
        }

        [Fact]
        public void Ingredient_round_trips_through_its_form_and_its_excel_row()
        {
            Ingredient ingredient = NewIngredient("Sulphites", IngredientCategory.Preservative);

            AssertSharedPropertiesMatch(ingredient, ingredient.ToDto(), minimum: 7);
            AssertSharedPropertiesMatch(ingredient.ToDto(), ingredient.ToDto().ToIngredient(), minimum: 7);
            AssertSharedPropertiesMatch(ingredient, ingredient.ToExcelDto(), minimum: 7);
            AssertSharedPropertiesMatch(ingredient.ToExcelDto(), ingredient.ToExcelDto().ToIngredient(), minimum: 7);
        }

        /// <summary>
        /// Stands in for the convention AutoMapper used to apply: a property with the same name and type must arrive unchanged.
        /// </summary>
        private static void AssertSharedPropertiesMatch(object source, object target, int minimum)
        {
            Dictionary<string, PropertyInfo> sourceProperties = source.GetType().GetProperties().ToDictionary(property => property.Name);
            int compared = 0;

            foreach (PropertyInfo targetProperty in target.GetType().GetProperties())
            {
                if (!sourceProperties.TryGetValue(targetProperty.Name, out PropertyInfo? sourceProperty) || sourceProperty.PropertyType != targetProperty.PropertyType)
                    continue;

                Assert.True(Equals(sourceProperty.GetValue(source), targetProperty.GetValue(target)), $"{target.GetType().Name}.{targetProperty.Name} was not mapped");
                compared++;
            }

            // Guards against a rename that would make the comparison silently skip fields.
            Assert.True(compared >= minimum, $"Only {compared} shared properties compared, expected at least {minimum}");
        }

        private static Product NewFullProduct()
        {
            Product product = new()
            {
                Id = Guid.NewGuid(),
                CreatedOn = new DateTime(2025, 9, 1, 10, 0, 0, DateTimeKind.Utc),
                CreatedBy = "creator",
                UpdatedOn = new DateTime(2025, 10, 1, 10, 0, 0, DateTimeKind.Utc),
                UpdatedBy = "editor",
                Name = "Alvarinho",
                Brand = "Quinta",
                Volume = 0.75f,
                Weight = 1.2f,
                AdditionalInformation = "VAT No. PT 500000000",
                Kind = ProductKind.Wine,
                WineInformation = new WineInformation { Vintage = 2025, Category = WineCategory.Wine, Colour = WineColour.White, Appellation = "Vinho Verde", Alcohol = 12.5f },
                PackagingGases = PackagingGases.BottledInAProtectiveAtmosphere,
                NutritionInformation = new NutritionInformation(),
                ResponsibleConsumption = new ResponsibleConsumption(),
                Certifications = new Certifications(),
                FoodBusinessOperator = new FoodBusinessOperator { Name = "Producer" },
                PackagingOperator = new PackagingOperator(),
                Logistics = new Logistics { Sku = "0849-25", Ean = 5601234560849 },
                Portability = new Portability { RedirectUrl = "https://example.test/alvarinho" }
            };

            product.Images.Add(NewImage(product.Id, 300));
            product.Images.Add(NewImage(product.Id, 900));
            product.ProductIngredients.Add(NewRow(product.Id, NewIngredient("Grapes", IngredientCategory.RawMaterial), order: 1));
            product.ProductIngredients.Add(NewRow(product.Id, NewIngredient("Sulphites", IngredientCategory.Preservative), order: 2));

            return product;
        }

        private static Image NewImage(Guid productId, int width) => new()
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            ContentType = "image/webp",
            Content = [(byte)(width % 256), 1, 2],
            Width = width,
            Height = width * 2,
            PixelDensity = width == 900 ? "3x" : "1x"
        };

        private static ProductIngredient NewRow(Guid productId, Ingredient ingredient, short order) => new()
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            IngredientId = ingredient.Id,
            Ingredient = ingredient,
            Order = order
        };

        private static Ingredient NewIngredient(string name, IngredientCategory category) => new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Category = category,
            ENumber = 220,
            Allergen = true,
            Custom = true,
            LocalizableStrings = new LocalizableStrings()
        };
    }
}
