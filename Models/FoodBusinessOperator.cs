using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ELabel.Models
{
    [Owned]
    [Display(Name = "Food business operator", Description = "The operator under whose name or business name the wine is marketed or, if it is not established in the Union, the importer (Article 8(1) of Regulation (EU) No 1169/2011). Its name and address follow an indication of Article 46 of Delegated Regulation (EU) 2019/33, such as bottled by.")]
    public class FoodBusinessOperator
    {
        [Column("FBOType")]
        [Ganss.Excel.Column("FBOType")]
        [Display(Name = "Type", Description = "Indication before the name, from Article 46 of Delegated Regulation (EU) 2019/33. Choose packager instead of bottler when the wine is not in bottles, such as a bag-in-box, a can or a keg.")]
        public FoodBusinessOperatorType Type { get; set; }

        [Column("FBOName")]
        [Ganss.Excel.Column("FBOName")]
        [Display(Name = "Name", Description = "Food business operator name.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? Name { get; set; }

        [Column("FBOAddress")]
        [Ganss.Excel.Column("FBOAddress")]
        [Display(Name = "Address", Description = "Food business operator address.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? Address { get; set; }

        [Column("FBOContact")]
        [Ganss.Excel.Column("FBOContact")]
        [Display(Name = "Contact", Description = "Email, website or phone number where consumers can reach the operator.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? Contact { get; set; }

        [Column("FBOAdditionalInfo")]
        [Ganss.Excel.Column("FBOAdditionalInfo")]
        [Display(Name = "Additional information", Description = "Optional indications, like a code, VAT number or additional Impressum information.")]
        [StringLength(100)]
        [DataType(DataType.MultilineText)]
        [MaxLength(100)]
        public string? AdditionalInfo { get; set; }

        public FoodBusinessOperator DeepCopy()
        {
            return (FoodBusinessOperator)this.MemberwiseClone();
        }
    }
}
