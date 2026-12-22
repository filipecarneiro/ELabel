using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELabel.Models
{
    [Owned]
    [Display(Name = "Food business operator", Description = "The operator under whose name or business name the wine is marketed or, if it is not established in the Union, the importer (Article 8(1) of Regulation (EU) No 1169/2011). Its name and address follow an indication of Article 46 of Delegated Regulation (EU) 2019/33, such as bottled by.")]
    public class FoodBusinessOperator : IValidatableObject
    {
        [Column("FBOType")]
        [Ganss.Excel.Column("FBOType")]
        [Display(Name = "Type", Description = "Indication before the name, from Article 46 of Delegated Regulation (EU) 2019/33. Choose packager instead of bottler when the wine is not in bottles, such as a bag-in-box, a can or a keg, and bottled for when another company bottled it on your behalf.")]
        public FoodBusinessOperatorType Type { get; set; }

        [Column("FBOName")]
        [Ganss.Excel.Column("FBOName")]
        [Display(Name = "Name", Description = "Name or business name of the operator.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? Name { get; set; }

        [Column("FBOAddress")]
        [Ganss.Excel.Column("FBOAddress")]
        [Display(Name = "Address", Description = "For the wine label the local administrative area and the Member State are enough (Article 46(1)(f) of Delegated Regulation (EU) 2019/33). Give the full postal address when the packaging manufacturer reuses it, as Article 15(6) of Regulation (EU) 2025/40 requires one.")]
        [StringLength(200)]
        [DataType(DataType.MultilineText)]
        [MaxLength(200)]
        public string? Address { get; set; }

        [Column("FBOContact")]
        [Ganss.Excel.Column("FBOContact")]
        [Display(Name = "Contact", Description = "Email or website where consumers can reach the operator, the electronic means of communication Article 15(6) of Regulation (EU) 2025/40 asks for when the packaging manufacturer reuses it.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? Contact { get; set; }

        [Column("FBOCode")]
        [Ganss.Excel.Column("FBOCode")]
        [Display(Name = "Code", Description = "Code the Member State of the head office set, which may replace one of the indications, supplemented by a reference to that Member State (Article 46(5) of Delegated Regulation (EU) 2019/33).")]
        [StringLength(50)]
        [DataType(DataType.Text)]
        [MaxLength(50)]
        public string? Code { get; set; }

        [Column("FBOBottlerName")]
        [Ganss.Excel.Column("FBOBottlerName")]
        [Display(Name = "Bottled by", Description = "Name of the company that bottled the wine on your behalf. Leave it empty to show only bottled for (Article 46(2) of Delegated Regulation (EU) 2019/33).")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? BottlerName { get; set; }

        [Column("FBOBottlerAddress")]
        [Ganss.Excel.Column("FBOBottlerAddress")]
        [Display(Name = "Bottler's address", Description = "Address of the company that bottled the wine on your behalf.")]
        [StringLength(200)]
        [DataType(DataType.MultilineText)]
        [MaxLength(200)]
        public string? BottlerAddress { get; set; }

        [Column("FBOBottlingPlace")]
        [Ganss.Excel.Column("FBOBottlingPlace")]
        [Display(Name = "Place of bottling", Description = "The exact place, when the wine was bottled elsewhere than at the bottler's premises and not in their immediate proximity (Article 46(2) of Delegated Regulation (EU) 2019/33).")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? BottlingPlace { get; set; }

        [Column("FBOBottlingCountry")]
        [Ganss.Excel.Column("FBOBottlingCountry")]
        [Display(Name = "Member State of bottling", Description = "Two-letter code, only when the wine was bottled in another Member State.")]
        [RegularExpression("^[A-Z]{2}$", ErrorMessage = Logistics.CountryCodeMessage)]
        [StringLength(2, ErrorMessage = Logistics.CountryCodeMessage)]
        [DataType(DataType.Text)]
        [MaxLength(2, ErrorMessage = Logistics.CountryCodeMessage)]
        public string? BottlingCountry { get; set; }

        public bool IsBottledFor() => Type == FoodBusinessOperatorType.BottledFor;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (IsBottledFor() && !string.IsNullOrWhiteSpace(BottlerName) && string.IsNullOrWhiteSpace(BottlerAddress))
                yield return new ValidationResult("Give the address of the company that bottled the wine, as bottled for … by … names both.", [nameof(BottlerAddress)]);

            if (!string.IsNullOrWhiteSpace(BottlingCountry) && string.IsNullOrWhiteSpace(BottlingPlace))
                yield return new ValidationResult("Give the exact place of bottling with its Member State.", [nameof(BottlingPlace)]);
        }

        /// <summary>A copy without the bottler when the type is not contract bottling, as only that indication names it.</summary>
        public FoodBusinessOperator WithoutUnusedBottler()
        {
            if (IsBottledFor() || (BottlerName is null && BottlerAddress is null))
                return this;

            FoodBusinessOperator other = DeepCopy();
            other.BottlerName = null;
            other.BottlerAddress = null;
            return other;
        }

        public FoodBusinessOperator DeepCopy()
        {
            return (FoodBusinessOperator)this.MemberwiseClone();
        }
    }
}
