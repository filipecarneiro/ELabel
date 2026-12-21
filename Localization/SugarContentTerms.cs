using ELabel.Models;

namespace ELabel.Localization
{
    /// <summary>
    /// Names the sugar content as Annex III of Delegated Regulation (EU) 2019/33 does: Part A for the sparkling wines whose
    /// sugar content Article 119(1)(g) of Regulation (EU) No 1308/2013 requires, Part B for every other product.
    /// Brut nature to extra dry exist only in Part A, medium sweet only in Part B.
    /// </summary>
    public static class SugarContentTerms
    {
        public static bool IsSparkling(WineCategory? category) =>
            category is >= WineCategory.SparklingWine and <= WineCategory.AeratedSparklingWine;

        public static string GlossaryTerm(WineSugarContent sugarContent, WineCategory? category) =>
            (sugarContent, IsSparkling(category)) switch
            {
                (WineSugarContent.BrutNature, _) => "brut nature",
                (WineSugarContent.ExtraBrut, _) => "extra brut",
                (WineSugarContent.Brut, _) => "brut",
                (WineSugarContent.ExtraDry, _) => "extra dry",
                (WineSugarContent.Dry, true) => "dry (sparkling wine)",
                (WineSugarContent.Dry, false) => "dry",
                (WineSugarContent.MediumDry, true) => "medium dry (sparkling wine)",
                (WineSugarContent.MediumDry, false) => "medium dry",
                (WineSugarContent.MediumSweet, _) => "medium sweet",
                (WineSugarContent.Sweet, true) => "sweet (sparkling wine)",
                (WineSugarContent.Sweet, false) => "sweet",
                _ => throw new ArgumentOutOfRangeException(nameof(sugarContent), sugarContent, "Annex III names no such sugar content."),
            };
    }
}
