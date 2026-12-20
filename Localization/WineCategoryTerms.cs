using ELabel.Models;

namespace ELabel.Localization
{
    /// <summary>
    /// Names the wine types that are product categories of Annex VII Part II of Regulation (EU) No 1308/2013.
    /// White, red, rosé and orange are colours, not categories, so they have no legal name and stay in the resources.
    /// </summary>
    public static class WineCategoryTerms
    {
        public static string? GlossaryTerm(WineType type) =>
            type switch
            {
                WineType.Sparkling => "sparkling wine",
                WineType.Fortified => "liqueur wine",
                _ => null,
            };
    }
}
