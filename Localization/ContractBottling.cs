namespace ELabel.Localization
{
    /// <summary>
    /// The contract bottling indication of Article 46(2) of Delegated Regulation (EU) 2019/33, 'bottled for (…)' or 'bottled for (…) by (…)',
    /// with the client and the bottler in the places each language gives them.
    /// </summary>
    public static class ContractBottling
    {
        public const string ForTerm = "bottled for";
        public const string ForByTerm = "bottled for by";

        /// <exception cref="KeyNotFoundException">The glossary lacks the indication in that language.</exception>
        public static string Compose(IGlossary glossary, string language, string? client, string? bottler)
        {
            bool byBottler = !string.IsNullOrWhiteSpace(bottler);
            string indication = glossary.GetOfficial(byBottler ? ForByTerm : ForTerm, language);
            return indication.Replace("{client}", client?.Trim() ?? string.Empty)
                             .Replace("{bottler}", byBottler ? bottler!.Trim() : string.Empty)
                             .Trim();
        }
    }
}
