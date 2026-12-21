using ELabel.Extensions;
using ELabel.Models;

namespace ELabel.Localization
{
    /// <summary>
    /// Names each category of Annex VII Part II of Regulation (EU) No 1308/2013 by its glossary term, and gives the term
    /// that Article 119(1)(a) adds to a de-alcoholised one.
    /// </summary>
    public static class WineCategoryTerms
    {
        public static string GlossaryTerm(WineCategory category) =>
            category switch
            {
                WineCategory.Wine => "wine",
                WineCategory.NewWineStillInFermentation => "new wine still in fermentation",
                WineCategory.LiqueurWine => "liqueur wine",
                WineCategory.SparklingWine => "sparkling wine",
                WineCategory.QualitySparklingWine => "quality sparkling wine",
                WineCategory.QualityAromaticSparklingWine => "quality aromatic sparkling wine",
                WineCategory.AeratedSparklingWine => "aerated sparkling wine",
                WineCategory.SemiSparklingWine => "semi-sparkling wine",
                WineCategory.AeratedSemiSparklingWine => "aerated semi-sparkling wine",
                WineCategory.GrapeMust => "grape must",
                WineCategory.PartiallyFermentedGrapeMust => "partially fermented grape must",
                // "concentrated grape must" is already the ingredient of Article 48a of Delegated Regulation (EU) 2019/33.
                WineCategory.ConcentratedGrapeMust => "concentrated grape must (category)",
                WineCategory.WineFromRaisinedGrapes => "wine from raisined grapes",
                WineCategory.WineOfOverripeGrapes => "wine of overripe grapes",
                _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Annex VII Part II has no such category."),
            };

        public static string? GlossaryTerm(Dealcoholisation dealcoholisation) =>
            dealcoholisation switch
            {
                Dealcoholisation.None => null,
                Dealcoholisation.Dealcoholised => "de-alcoholised",
                Dealcoholisation.PartiallyDealcoholised => "partially de-alcoholised",
                _ => throw new ArgumentOutOfRangeException(nameof(dealcoholisation), dealcoholisation, "Article 119(1)(a) has no such term."),
            };

        /// <summary>The resource key of the colour; the label shows it on its own, after the category.</summary>
        public static string ResourceKey(WineColour colour) => EnumHelper.GetDisplayName(colour)!;
    }
}
