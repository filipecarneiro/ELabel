namespace ELabel.Models
{
    /// <summary>
    /// The minimum alcoholic strength of each category before de-alcoholisation, in % vol., as Annex VII Part II of
    /// Regulation (EU) No 1308/2013 sets it. Only the categories that point (1) and points (4) to (9) let be de-alcoholised have one.
    /// </summary>
    public static class CategoryMinimumAlcohol
    {
        public static bool AllowsDealcoholisation(WineCategory category) =>
            category is WineCategory.Wine or (>= WineCategory.SparklingWine and <= WineCategory.AeratedSemiSparklingWine);

        /// <summary>Whether the minimum depends on the wine-growing zone; only wine and the wine aerated sparkling wine is made from do.</summary>
        public static bool NeedsZone(WineCategory category) =>
            category is WineCategory.Wine or WineCategory.AeratedSparklingWine;

        public static float? For(WineCategory category, WineGrowingZone? zone, bool protectedIndication) =>
            category switch
            {
                WineCategory.Wine when protectedIndication => 4.5f,
                WineCategory.Wine or WineCategory.AeratedSparklingWine => ForZone(zone),
                // Points (4) and (5) set the total strength of the cuvée, the only strength they set.
                WineCategory.SparklingWine => 8.5f,
                WineCategory.QualitySparklingWine => 9f,
                WineCategory.QualityAromaticSparklingWine => 6f,
                WineCategory.SemiSparklingWine or WineCategory.AeratedSemiSparklingWine => 7f,
                _ => null,
            };

        private static float? ForZone(WineGrowingZone? zone) =>
            zone switch
            {
                WineGrowingZone.AOrB => 8.5f,
                WineGrowingZone.C => 9f,
                _ => null,
            };
    }
}
