using ELabel.Validation;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;

namespace ELabel.Models
{
    [Owned]
    [Display(Description = "Compulsory particulars of Article 119(1) of Regulation (EU) No 1308/2013 (category, PDO or PGI, actual alcoholic strength, sugar content of sparkling wines) and optional ones of Article 120 of Regulation (EU) No 1308/2013, such as the vintage. They stay compulsory on the bottle; the e-label repeats them.")]
    public class WineInformation : IValidatableObject
    {
        [Column("WineVintage")]
        [Display(Name = "Vintage", Description = "The year that the wine was produced. Do not fill for non-vintage wines.")]
        [DisplayFormat(DataFormatString = "{0:D4}")]
        [Range(1, 2099)]
        public ushort? Vintage { get; set; }

        [Column("WineCategory")]
        [Compulsory(ErrorMessage = "Give the category of the wine, a compulsory particular of Article 119(1)(a) of Regulation (EU) No 1308/2013.")]
        [Display(Name = "Category", Description = "Category of the grapevine product in Annex VII Part II of Regulation (EU) No 1308/2013.")]
        [EnumDataType(typeof(WineCategory))]
        public WineCategory? Category { get; set; }

        [Column("WineColour")]
        [Display(Name = "Colour", Description = "Colour of the wine, shown after its category.")]
        [EnumDataType(typeof(WineColour))]
        public WineColour? Colour { get; set; }

        [Column("WineSugarContent")]
        [RequiredIf($"{nameof(Category)}={nameof(WineCategory.SparklingWine)}|{nameof(WineCategory.QualitySparklingWine)}|{nameof(WineCategory.QualityAromaticSparklingWine)}|{nameof(WineCategory.AeratedSparklingWine)}",
                    ErrorMessage = "A sparkling wine needs its sugar content (Article 52 of Delegated Regulation (EU) 2019/33).")]
        [Display(Name = "Sugar content", Description = "Term of Annex III of Delegated Regulation (EU) 2019/33: compulsory for sparkling wines, optional for the others.")]
        [EnumDataType(typeof(WineSugarContent))]
        public WineSugarContent? SugarContent { get; set; }

        [Column("WineAppellation")]
        [Display(Name = "Appellation", Description = "Wine legally defined and protected geographical indication.")]
        [StringLength(100)]
        [DataType(DataType.Text)]
        [MaxLength(100)]
        public string? Appellation { get; set; }

        [Column("WineAlcohol")]
        [Compulsory(ErrorMessage = "Give the actual alcoholic strength, a compulsory particular of Article 119(1)(c) of Regulation (EU) No 1308/2013.")]
        [Display(Name = "Alcohol", Description = "Alcohol on label (% vol.)")]
        [DisplayFormat(DataFormatString = "{0:G} % vol.")]
        [Range(0, 100)]
        public float? Alcohol { get; set; }

        [Column("WineDealcoholisation")]
        [Display(Name = "De-alcoholisation", Description = "The term Article 119(1)(a) of Regulation (EU) No 1308/2013 adds to the category of a wine that underwent de-alcoholisation.")]
        [EnumDataType(typeof(Dealcoholisation))]
        public Dealcoholisation Dealcoholisation { get; set; }

        [Column("WineGrowingZone")]
        [RequiredIf($"{nameof(Dealcoholisation)}={nameof(Dealcoholisation.PartiallyDealcoholised)}", $"{nameof(Category)}={nameof(WineCategory.Wine)}", $"{nameof(ProtectedIndication)}=false",
                    RequiredIfAttribute.Or,
                    $"{nameof(Dealcoholisation)}={nameof(Dealcoholisation.PartiallyDealcoholised)}", $"{nameof(Category)}={nameof(WineCategory.AeratedSparklingWine)}",
                    ErrorMessage = "A partially de-alcoholised wine needs its wine-growing zone.")]
        [Display(Name = "Wine-growing zone", Description = "Zone of Appendix I to Annex VII of Regulation (EU) No 1308/2013 where the grapes were harvested. It sets the minimum strength of the category.")]
        [EnumDataType(typeof(WineGrowingZone))]
        public WineGrowingZone? GrowingZone { get; set; }

        [Column("WineProtectedIndication")]
        [Display(Name = "PDO or PGI", Description = "The wine has a protected designation of origin or a protected geographical indication, which lowers the minimum strength of wine to 4,5 % vol.")]
        public bool ProtectedIndication { get; set; }

        // TODO: Grape varieties

        // TODO: Production method (Traditional method, Barrel aged, Stainless steel fermented, Cask aged, etc.)

        public WineInformation DeepCopy()
        {
            return (WineInformation)this.MemberwiseClone();
        }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Dealcoholisation == Dealcoholisation.None)
                yield break;

            // A missing category or alcohol is reported by Compulsory.
            if (Category is not WineCategory category || Alcohol is not float alcohol)
                yield break;

            if (!CategoryMinimumAlcohol.AllowsDealcoholisation(category))
            {
                yield return new ValidationResult("Only wine and the sparkling and semi-sparkling wines of points 4 to 9 of Annex VII Part II may be de-alcoholised.", [nameof(Dealcoholisation)]);
                yield break;
            }

            if (Dealcoholisation == Dealcoholisation.Dealcoholised)
            {
                if (alcohol > 0.5f)
                    yield return new ValidationResult("A de-alcoholised wine has no more than 0,5 % vol.", [nameof(Alcohol)]);
                yield break;
            }

            if (alcohol <= 0.5f)
                yield return new ValidationResult("A partially de-alcoholised wine has more than 0,5 % vol.", [nameof(Alcohol)]);

            // A missing wine-growing zone is reported by RequiredIf.
            if (CategoryMinimumAlcohol.For(category, GrowingZone, ProtectedIndication) is float minimum && alcohol >= minimum)
                yield return new ValidationResult($"A partially de-alcoholised wine has less than the {minimum.ToString(CultureInfo.InvariantCulture)} % vol. its category needs before de-alcoholisation.", [nameof(Alcohol)]);
        }
    }
}
