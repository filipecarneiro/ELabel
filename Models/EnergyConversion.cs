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

        public const float KilojoulesPerGramOfAlcohol = 29f;
        public const float KilojoulesPerGramOfCarbohydrate = 17f;
        public const float KilojoulesPerGramOfOrganicAcid = 13f;

        // Not in Annex XIV: grams of ethanol in a litre for each % vol., from its density of 0.79 g/ml.
        public const float GramsOfAlcoholPerLitrePerPercent = 7.9f;

        // Not in Annex XIV: the thermochemical calorie, for kilojoules a producer left out of an energy typed in kilocalories.
        public const float KilojoulesPerKilocalorie = 4.184f;
    }
}
