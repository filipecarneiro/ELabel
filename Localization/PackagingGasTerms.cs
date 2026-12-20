using ELabel.Models;

namespace ELabel.Localization
{
    /// <summary>
    /// The particulars Article 48a(6) of Delegated Regulation (EU) 2019/33 lets replace the packaging gases in the list of ingredients.
    /// </summary>
    public static class PackagingGasTerms
    {
        public static string? GlossaryTerm(PackagingGases gases) =>
            gases switch
            {
                PackagingGases.BottledInAProtectiveAtmosphere => "bottled in a protective atmosphere",
                PackagingGases.BottlingMayHappenInAProtectiveAtmosphere => "bottling may happen in a protective atmosphere",
                _ => null,
            };
    }
}
