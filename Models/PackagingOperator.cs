using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELabel.Models
{
    /// <summary>
    /// The contact that Articles 15(6) and 18(3) of Regulation (EU) 2025/40 require of the packaging's manufacturer or importer.
    /// Article 15(7) keeps it apart from the food business operator, even when both are the same company.
    /// </summary>
    [Owned]
    [Display(Name = "Packaging manufacturer", Description = "Name, postal address and contact of the manufacturer or importer of the packaging, required by Articles 15(6) and 18(3) of Regulation (EU) 2025/40 since 12 August 2026. The manufacturer is normally whoever fills the wine or markets it under its brand, so it is often the food business operator.")]
    public class PackagingOperator : IValidatableObject
    {
        [Column("PackagingOperatorRole")]
        [Ganss.Excel.Column("PackagingOperatorRole")]
        [Display(Name = "Role", Description = "Manufacturer of the packaged product, or the importer when it comes from outside the Union.")]
        public PackagingOperatorRole Role { get; set; }

        [Column("PackagingOperatorSameAsFBO")]
        [Ganss.Excel.Column("PackagingOperatorSameAsFBO")]
        [Display(Name = "Same as the food business operator", Description = "Use the name, address and contact of the food business operator.")]
        public bool SameAsOperator { get; set; }

        [Column("PackagingOperatorName")]
        [Ganss.Excel.Column("PackagingOperatorName")]
        [Display(Name = "Name", Description = "Name, registered trade name or registered trademark.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? Name { get; set; }

        [Column("PackagingOperatorTradeName")]
        [Ganss.Excel.Column("PackagingOperatorTradeName")]
        [Display(Name = "Registered trade name or trademark", Description = "Required of an importer beside its name (Article 18(3) of Regulation (EU) 2025/40); a manufacturer may give it instead of its name.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? TradeName { get; set; }

        [Column("PackagingOperatorAddress")]
        [Ganss.Excel.Column("PackagingOperatorAddress")]
        [Display(Name = "Postal address", Description = "A single postal address where the manufacturer or importer can be contacted.")]
        [StringLength(200)]
        [DataType(DataType.MultilineText)]
        [MaxLength(200)]
        public string? Address { get; set; }

        [Column("PackagingOperatorContact")]
        [Ganss.Excel.Column("PackagingOperatorContact")]
        [Display(Name = "Contact", Description = "Email or website, the electronic means of communication to give where available.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? Contact { get; set; }

        /// <summary>What the label shows: the food business operator's details when the two are the same company.</summary>
        public PackagingOperator Resolve(FoodBusinessOperator? foodBusinessOperator) =>
            SameAsOperator
                ? new PackagingOperator { Role = Role, SameAsOperator = true, Name = foodBusinessOperator?.Name, TradeName = TradeName, Address = foodBusinessOperator?.Address, Contact = foodBusinessOperator?.Contact }
                : DeepCopy();

        public bool IsShown() => Role != PackagingOperatorRole.None && (!string.IsNullOrWhiteSpace(Name) || !string.IsNullOrWhiteSpace(TradeName) || !string.IsNullOrWhiteSpace(Address));

        /// <summary>A shared contact needs the operator's address; its name falls back to the producer's.</summary>
        public string? SameAsOperatorError(FoodBusinessOperator? foodBusinessOperator) =>
            Role != PackagingOperatorRole.None && SameAsOperator && string.IsNullOrWhiteSpace(foodBusinessOperator?.Address)
                ? "The packaging manufacturer is the same as the food business operator, so give the operator's address."
                : null;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Role == PackagingOperatorRole.Importer && string.IsNullOrWhiteSpace(TradeName))
                yield return new ValidationResult("Give the registered trade name or trademark, which an importer gives beside its name.", [nameof(TradeName)]);

            if (Role == PackagingOperatorRole.None || SameAsOperator)
                yield break;

            if (string.IsNullOrWhiteSpace(Name))
                yield return new ValidationResult("Give the name, registered trade name or registered trademark.", [nameof(Name)]);

            if (string.IsNullOrWhiteSpace(Address))
                yield return new ValidationResult("Give the postal address where consumers can contact the manufacturer or importer.", [nameof(Address)]);
        }

        public PackagingOperator DeepCopy()
        {
            return (PackagingOperator)this.MemberwiseClone();
        }
    }
}
