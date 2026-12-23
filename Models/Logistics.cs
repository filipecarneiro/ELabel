using ELabel.Validation;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELabel.Models
{
    [Owned]
    [Display(Name = "Logistics", Description = "The country of origin gives the indication of provenance of Article 45 of Delegated Regulation (EU) 2019/33. The e-label shows the EAN/GTIN; the SKU stays in the admin.")]
    public class Logistics
    {
        public const string CountryCodeMessage = "Choose a country from the list; a file gives its two-letter ISO 3166-1 code in capitals, such as PT.";
        public const string MemberStateMessage = "Choose a Member State from the list; a file gives its two-letter ISO 3166-1 code in capitals, such as ES.";

        [Column("Country")]
        [Display(Name = "Country of origin", Description = "Stored and exported as its ISO 3166-1 code.")]
        [CountryCode(ErrorMessage = CountryCodeMessage)]
        [StringLength(2, ErrorMessage = CountryCodeMessage)]
        [DataType(DataType.Text)]
        [MaxLength(2, ErrorMessage = CountryCodeMessage)]
        public string? Country { get; set; }

        [Column("Sku")]
        [Display(Name = "SKU Code", Description = "Enter your internal Stock Keeping Unit (SKU) text code.")]
        [RegularExpression("^[A-Z0-9/-]{3,}$", ErrorMessage = "Please use only capital letters (A-Z), numbers (0-9) and hyphen")]
        [StringLength(20)]
        [DataType(DataType.Text)]
        [MaxLength(20)]
        public string? Sku { get; set; }

        [Column("Ean")]
        [Display(Name = "EAN/GTIN", Description = "Enter your European Article Number (EAN) or Global Trade Item Number (GTIN) of your product.")]
        [DisplayFormat(DataFormatString = "{0:G0}")]
        [RegularExpression("^(\\d{12,14})$", ErrorMessage = "Invalid GTIN (12, 13 or 14 digits)")]
        [Ganss.Excel.DataFormat(1)] // Formats the Excel column as number without decimals ("0")
        public ulong? Ean { get; set; }

        public Logistics DeepCopy()
        {
            return (Logistics)this.MemberwiseClone();
        }
    }
}
