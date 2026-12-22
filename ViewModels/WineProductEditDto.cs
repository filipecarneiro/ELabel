using ELabel.Models;
using ELabel.Validation;
using System.ComponentModel.DataAnnotations;

namespace ELabel.ViewModels
{

    public class WineProductEditDto
    {
        [Required]
        public required Guid Id { get; set; }

        [Required]
        [Display(Name = "Name", Description = "This is the name of the product as you have it in your bottle, without the vintage.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        public required string Name { get; set; }

        [Display(Name = "Brand", Description = "Brand, producer or product marketing name.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        public string? Brand { get; set; }

        [Display(Name = "Net volume", Description = "Enter the volume of the liquid in liters.")]
        [Compulsory(ErrorMessage = Product.VolumeRequiredMessage)]
        [Range(typeof(float), Product.MinVolume, Product.MaxVolume, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = Product.VolumeRangeMessage)]
        public float? Volume { get; set; }

        /*
         * Details
         */

        //public ImageDto? Image { get; set; }

        public required WineInformation WineInformation { get; set; } = new();

        /*
         * Ingredients
         */

        [Display(Description = "The list of ingredients of Article 119(1)(i) of Regulation (EU) No 1308/2013. It may be given on the e-label alone, but the allergens, after the word contains, must also be on the bottle (Article 119(5) of Regulation (EU) No 1308/2013).")]
        public List<ProductIngredientDto> ProductIngredients { get; } = new();

        [Display(Name = "Packaging gases", Description = "The particular of Article 48a(6) of Delegated Regulation (EU) 2019/33 for gases used in packaging, such as bottled in a protective atmosphere.")]
        [EnumDataType(typeof(PackagingGases))]
        public required PackagingGases PackagingGases { get; set; }

        /*
         * Nutrition declaration
         */

        public required NutritionInformation NutritionInformation { get; set; } = new();

        public required ResponsibleConsumption ResponsibleConsumption { get; set; } = new();

        public required Certifications Certifications { get; set; } = new();

        public required FoodBusinessOperator FoodBusinessOperator { get; set; } = new();

        public required PackagingOperator PackagingOperator { get; set; } = new();

        public required Logistics Logistics { get; set; } = new();

        public required Portability Portability { get; set; } = new();

        [Display(Name = "Additional information", Description = "Free text shown in its own block at the end of the e-label, apart from the operators, such as a VAT number or a legal notice.")]
        [StringLength(100)]
        [DataType(DataType.MultilineText)]
        [MaxLength(100)]
        public string? AdditionalInformation { get; set; }
    }
}
