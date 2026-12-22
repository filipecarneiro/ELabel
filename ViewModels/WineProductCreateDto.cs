using ELabel.Models;
using ELabel.Validation;
using System.ComponentModel.DataAnnotations;

namespace ELabel.ViewModels
{

    public class WineProductCreateDto
    {
        [Required]
        [Display(Name = "Product name", Description = "This is the name of the product as you have it in your bottle, without the vintage.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        public required string Name { get; set; }

        [Display(Name = "Net volume", Description = "Enter the volume of the liquid in liters.")]
        [Compulsory(ErrorMessage = Product.VolumeRequiredMessage)]
        [Range(typeof(float), Product.MinVolume, Product.MaxVolume, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = Product.VolumeRangeMessage)]
        public float? Volume { get; set; }

        /*
         * Wine Details
         */

        public required WineInformation WineInformation { get; set; } = new();
    }
}
