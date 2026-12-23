using System.Collections.Frozen;

namespace ELabel.Localization
{
    /// <summary>The Member States of the European Union by ISO 3166-1 alpha-2 code.</summary>
    public static class MemberStates
    {
        // ISO 3166-1 gives Greece GR; EU texts write EL, which the country table does not key by.
        public static readonly FrozenSet<string> Codes = FrozenSet.ToFrozenSet(
        [
            "AT", "BE", "BG", "CY", "CZ", "DE", "DK", "EE", "ES", "FI", "FR", "GR", "HR", "HU",
            "IE", "IT", "LT", "LU", "LV", "MT", "NL", "PL", "PT", "RO", "SE", "SI", "SK",
        ]);
    }
}
