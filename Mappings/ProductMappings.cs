using ELabel.Models;
using ELabel.ViewModels;

namespace ELabel.Mappings
{
    /// <summary>
    /// Maps products to and from their view models. Owned types such as <see cref="WineInformation"/> are shared by reference, not copied.
    /// </summary>
    public static class ProductMappings
    {
        public static WineProductDetailsDto ToDetailsDto(this Product product)
        {
            return new WineProductDetailsDto
            {
                Id = product.Id,
                CreatedOn = product.CreatedOn,
                CreatedBy = product.CreatedBy,
                UpdatedOn = product.UpdatedOn,
                UpdatedBy = product.UpdatedBy,
                Name = product.Name,
                Brand = product.Brand,
                Volume = product.Volume,
                Images = product.Images.Select(image => image.ToDto()).ToList(),
                WineInformation = product.WineInformation,
                ProductIngredients = product.ProductIngredients.Select(productIngredient => productIngredient.ToDto()).ToList(),
                PackagingGases = product.PackagingGases,
                AdditionalInformation = product.AdditionalInformation,
                NutritionInformation = product.NutritionInformation,
                ResponsibleConsumption = product.ResponsibleConsumption,
                Certifications = product.Certifications,
                FoodBusinessOperator = product.FoodBusinessOperator,
                PackagingOperator = product.PackagingOperator,
                Logistics = product.Logistics,
                Portability = product.Portability,
                Title = product.GetTitle(),
                Code = product.GetCode()
            };
        }

        public static LabelDto ToLabelDto(this Product product)
        {
            return new LabelDto
            {
                Id = product.Id,
                Name = product.Name,
                Brand = product.Brand,
                Volume = product.Volume,
                Images = product.Images.Select(image => image.ToDto()).ToList(),
                WineInformation = product.WineInformation,
                ProductIngredients = product.ProductIngredients.Select(productIngredient => productIngredient.ToDto()).ToList(),
                PackagingGases = product.PackagingGases,
                AdditionalInformation = product.AdditionalInformation,
                NutritionInformation = product.NutritionInformation,
                ResponsibleConsumption = product.ResponsibleConsumption,
                Certifications = product.Certifications,
                FoodBusinessOperator = product.FoodBusinessOperator,
                PackagingOperator = product.PackagingOperator,
                Logistics = product.Logistics,
                Portability = product.Portability,
                Title = product.GetTitle()
            };
        }

        public static WineProductEditDto ToEditDto(this Product product)
        {
            WineProductEditDto editDto = new()
            {
                Id = product.Id,
                Name = product.Name,
                Brand = product.Brand,
                Volume = product.Volume,
                WineInformation = product.WineInformation,
                PackagingGases = product.PackagingGases,
                AdditionalInformation = product.AdditionalInformation,
                NutritionInformation = product.NutritionInformation,
                ResponsibleConsumption = product.ResponsibleConsumption,
                Certifications = product.Certifications,
                FoodBusinessOperator = product.FoodBusinessOperator,
                PackagingOperator = product.PackagingOperator,
                Logistics = product.Logistics,
                Portability = product.Portability
            };

            editDto.ProductIngredients.AddRange(product.ProductIngredients.Select(productIngredient => productIngredient.ToDto()));

            return editDto;
        }

        /// <summary>
        /// Copies the edited fields onto a loaded product. Identity, kind, weight, audit and collections stay as they are.
        /// </summary>
        public static void ApplyTo(this WineProductEditDto editDto, Product product)
        {
            product.Name = editDto.Name;
            product.Brand = editDto.Brand;
            product.Volume = editDto.Volume;
            product.WineInformation = editDto.WineInformation;
            product.PackagingGases = editDto.PackagingGases;
            product.AdditionalInformation = editDto.AdditionalInformation;
            product.NutritionInformation = editDto.NutritionInformation;
            product.ResponsibleConsumption = editDto.ResponsibleConsumption;
            product.Certifications = editDto.Certifications;
            product.FoodBusinessOperator = editDto.FoodBusinessOperator.WithoutUnusedBottler();
            product.PackagingOperator = editDto.PackagingOperator;
            product.Logistics = editDto.Logistics;
            product.Portability = editDto.Portability;
        }

        /// <summary>
        /// Builds a new wine; the audit fields are filled in when it is saved.
        /// </summary>
        public static Product ToProduct(this WineProductCreateDto createDto)
        {
            return new Product
            {
                Id = Guid.NewGuid(),
                CreatedOn = default,
                CreatedBy = string.Empty,
                UpdatedOn = default,
                UpdatedBy = string.Empty,
                Kind = ProductKind.Wine,
                Name = createDto.Name,
                Volume = createDto.Volume,
                WineInformation = createDto.WineInformation,
                PackagingGases = PackagingGases.None,
                NutritionInformation = new(),
                ResponsibleConsumption = new(),
                Certifications = new(),
                FoodBusinessOperator = new(),
                PackagingOperator = new(),
                Logistics = new(),
                Portability = new()
            };
        }

        public static ProductExcelDto ToExcelDto(this Product product)
        {
            return new ProductExcelDto
            {
                Id = product.Id,
                CreatedOn = product.CreatedOn,
                CreatedBy = product.CreatedBy,
                UpdatedOn = product.UpdatedOn,
                UpdatedBy = product.UpdatedBy,
                Name = product.Name,
                Brand = product.Brand,
                Volume = product.Volume,
                ImageDataUrl = product.Images.OrderByDescending(image => image.Width).FirstOrDefault()?.DataUrl,
                WineInformation = product.WineInformation,
                IngredientIdList = product.ProductIngredients.OrderBy(productIngredient => productIngredient.Order).Select(productIngredient => productIngredient.IngredientId).ToList(),
                PackagingGases = product.PackagingGases,
                AdditionalInformation = product.AdditionalInformation,
                NutritionInformation = product.NutritionInformation,
                ResponsibleConsumption = product.ResponsibleConsumption,
                Certifications = product.Certifications,
                FoodBusinessOperator = product.FoodBusinessOperator,
                PackagingOperator = product.PackagingOperator,
                Logistics = product.Logistics,
                Portability = product.Portability,
                Code = product.GetCode()
            };
        }

        /// <summary>
        /// Builds a product from an imported row; images and ingredients are imported separately.
        /// </summary>
        public static Product ToProduct(this ProductExcelDto excelDto)
        {
            return new Product
            {
                Id = excelDto.Id,
                CreatedOn = excelDto.CreatedOn,
                CreatedBy = excelDto.CreatedBy,
                UpdatedOn = excelDto.UpdatedOn,
                UpdatedBy = excelDto.UpdatedBy,
                Kind = ProductKind.Wine,
                Name = excelDto.Name,
                Brand = excelDto.Brand,
                Volume = excelDto.Volume,
                WineInformation = excelDto.WineInformation,
                PackagingGases = excelDto.PackagingGases,
                AdditionalInformation = excelDto.AdditionalInformation,
                NutritionInformation = excelDto.NutritionInformation,
                ResponsibleConsumption = excelDto.ResponsibleConsumption,
                Certifications = excelDto.Certifications,
                FoodBusinessOperator = excelDto.FoodBusinessOperator.WithoutUnusedBottler(),
                PackagingOperator = excelDto.PackagingOperator,
                Logistics = excelDto.Logistics,
                Portability = excelDto.Portability
            };
        }

        public static ImageDto ToDto(this Image image)
        {
            return new ImageDto
            {
                Id = image.Id,
                MediaType = image.MediaType,
                Width = image.Width,
                Height = image.Height,
                PixelDensity = image.PixelDensity
            };
        }

        public static ProductIngredientDto ToDto(this ProductIngredient productIngredient)
        {
            return new ProductIngredientDto
            {
                Id = productIngredient.Id,
                ProductId = productIngredient.ProductId,
                IngredientId = productIngredient.IngredientId,
                Order = productIngredient.Order,
                Ingredient = productIngredient.Ingredient?.ToDto()
            };
        }
    }
}
