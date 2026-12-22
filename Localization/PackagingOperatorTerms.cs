using ELabel.Models;

namespace ELabel.Localization
{
    /// <summary>
    /// The term Article 3(1) of Regulation (EU) 2025/40 defines for the operator that heads the packaging contact on the label.
    /// </summary>
    public static class PackagingOperatorTerms
    {
        public static string? GlossaryTerm(PackagingOperatorRole role) =>
            role switch
            {
                PackagingOperatorRole.Manufacturer => "manufacturer",
                PackagingOperatorRole.Importer => "importer",
                _ => null,
            };
    }
}
