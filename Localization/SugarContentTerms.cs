using ELabel.Models;

namespace ELabel.Localization
{
    /// <summary>
    /// Names the sugar content as Annex III of Delegated Regulation (EU) 2019/33 does: Part A for sparkling wine,
    /// Part B for every other product. Brut nature to extra dry exist only in Part A, medium sweet only in Part B.
    /// </summary>
    public static class SugarContentTerms
    {
        public static string GlossaryTerm(WineSugarContent sugarContent, WineType? type) =>
            (sugarContent, type == WineType.Sparkling) switch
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
