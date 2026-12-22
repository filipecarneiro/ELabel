using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ELabel.Models
{
    /// <summary>
    /// The lab values the admin's energy calculator reads; admin.js holds the formula.
    /// </summary>
    public class LabAnalysis
    {
        [Display(Name = "Alcohol", Description = "Actual alcoholic strength, as measured by the lab.")]
        public float? Alcohol { get; set; }

        [Display(Name = "Residual sugar", Description = "Glucose and fructose.")]
        public float? ResidualSugar { get; set; }

        [Display(Name = "Total acidity", Description = "Expressed as tartaric acid.")]
        public float? TotalAcidity { get; set; }
    }

    [Owned]
    public class Energy
    {
        public Energy()
        {
            Kilocalorie = 0;
            Kilojoule = null;
        }

        public Energy(float kilocalorie)
        {
            Kilocalorie = kilocalorie;
            Kilojoule = null;
        }

        public Energy(float kilocalorie, float? kilojoule)
        {
            Kilocalorie = kilocalorie;
            Kilojoule = kilojoule;
        }

        [Display(Name = "Kilocalories", Description = "Energy (kcal)")]
        [DisplayFormat(DataFormatString = "{0:G} kcal")]
        [Range(0d, double.MaxValue, ErrorMessage = NutritionInformation.NotNegativeMessage)]
        public float Kilocalorie { get; set; }

        [Display(Name = "Kilojoules", Description = "Energy (kJ)")]
        [DisplayFormat(DataFormatString = "{0:G} kJ")]
        [Range(0d, double.MaxValue, ErrorMessage = NutritionInformation.NotNegativeMessage)]
        public float? Kilojoule { get; set; }


        [Display(Name = "Kilojoules", Description = "Energy (kJ)")]
        [DisplayFormat(DataFormatString = "{0:G} kJ")]
        [Ganss.Excel.Ignore]
        public float KilojouleValue
        {
            get
            {
                if (Kilojoule != null)
                    return Kilojoule.Value;

                return MathF.Round(EnergyConversion.KilojoulesPerKilocalorie * Kilocalorie, 1);
            }
        }
    }

    [Owned]
    [Display(Description = "The nutrition declaration of Article 119(1)(h) of Regulation (EU) No 1308/2013, per 100 ml. The bottle may show only the energy value, as E, when the full declaration is on the e-label (Article 119(4) of Regulation (EU) No 1308/2013).")]
    public class NutritionInformation
    {
        // From a sip to a litre; zero would divide the per-100 ml column by nothing, a negative one flips every sign.
        public const string MinPortion = "1";
        public const string MaxPortion = "1000";
        public const string PortionRangeMessage = "The portion must be between 1 and 1000 ml.";
        public const string NotNegativeMessage = "{0} cannot be negative.";

        [Display(Name = "Portion", Description = "Volume of a portion (ml)")]
        [DisplayFormat(DataFormatString = "{0:G} ml")]
        [Range(typeof(float), MinPortion, MaxPortion, ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = PortionRangeMessage)]
        public float PortionVolume { get; set; } = 100f;

        [Display(Name = "Energy", Description = "Energy (kcal/kJ)")]
        public Energy Energy { get; set; } = new();

        [Display(Name = "Fat", Description = "Fat (g)")]
        [DisplayFormat(DataFormatString = "{0:G} g")]
        [Range(0d, double.MaxValue, ErrorMessage = NutritionInformation.NotNegativeMessage)]
        public float FatTotal { get; set; } = 0;

        [Display(Name = "Saturates", Description = "Saturated fat (g)")]
        [DisplayFormat(DataFormatString = "{0:G} g")]
        [Range(0d, double.MaxValue, ErrorMessage = NutritionInformation.NotNegativeMessage)]
        public float FatSaturates { get; set; } = 0;

        [Display(Name = "Carbohydrate", Description = "Carbohydrate (g)")]
        [DisplayFormat(DataFormatString = "{0:G} g")]
        [Range(0d, double.MaxValue, ErrorMessage = NutritionInformation.NotNegativeMessage)]
        public float CarbohydrateTotal { get; set; } = 0;

        [Display(Name = "Sugar", Description = "Sugar carbohydrate (g)")]
        [DisplayFormat(DataFormatString = "{0:G} g")]
        [Range(0d, double.MaxValue, ErrorMessage = NutritionInformation.NotNegativeMessage)]
        public float CarbohydrateSugar { get; set; } = 0;

        [Display(Name = "Protein", Description = "Protein (g)")]
        [DisplayFormat(DataFormatString = "{0:G} g")]
        [Range(0d, double.MaxValue, ErrorMessage = NutritionInformation.NotNegativeMessage)]
        public float Protein { get; set; } = 0;

        [Display(Name = "Salt", Description = "Salt (g)")]
        [DisplayFormat(DataFormatString = "{0:G} g")]
        [Range(0d, double.MaxValue, ErrorMessage = NutritionInformation.NotNegativeMessage)]
        public float Salt { get; set; } = 0;

        /// <summary>
        /// The same declaration for another volume, as Article 32(2) of 1169/2011 requires it per 100 ml.
        /// </summary>
        public NutritionInformation ScaledTo(float millilitres)
        {
            float factor = millilitres / PortionVolume;

            return new NutritionInformation
            {
                PortionVolume = millilitres,
                Energy = new Energy(Energy.Kilocalorie * factor, Energy.Kilojoule * factor),
                FatTotal = FatTotal * factor,
                FatSaturates = FatSaturates * factor,
                CarbohydrateTotal = CarbohydrateTotal * factor,
                CarbohydrateSugar = CarbohydrateSugar * factor,
                Protein = Protein * factor,
                Salt = Salt * factor
            };
        }

        public NutritionInformation DeepCopy()
        {
            NutritionInformation other = (NutritionInformation)this.MemberwiseClone();

            other.Energy = new Energy(this.Energy.Kilocalorie, this.Energy.Kilojoule);

            return other;
        }
    }
}
