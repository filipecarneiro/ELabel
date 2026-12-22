namespace ELabel.Models
{
    /// <summary>
    /// Conversion factors of Annex XIV of Regulation (EU) No 1169/2011, which the admin's energy calculator applies to a lab analysis.
    /// </summary>
    public static class EnergyConversion
    {
        public const float KilocaloriesPerGramOfAlcohol = 7f;
        public const float KilocaloriesPerGramOfCarbohydrate = 4f;
        public const float KilocaloriesPerGramOfOrganicAcid = 3f;

        // Not in Annex XIV: grams of ethanol in a litre for each % vol., from its density of 0.79 g/ml.
        public const float GramsOfAlcoholPerLitrePerPercent = 7.9f;

        public const float KilojoulesPerKilocalorie = 4.184f;
    }
}
