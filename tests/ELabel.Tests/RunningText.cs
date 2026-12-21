namespace ELabel.Tests
{
    /// <summary>The law's wording of a title or table cell as the label writes it inside a sentence, where only German capitalises nouns.</summary>
    internal static class RunningText
    {
        // Names that start with a place keep its capital in these languages.
        private static readonly HashSet<(string Term, string Language)> ProperStart =
        [
            ("aleppo pine resin", "en"),
            ("aleppo pine resin", "fi"),
            ("aleppo pine resin", "hu"),
        ];

        // A capital followed by another (L-ascorbic, E 220) is a symbol, not a sentence start.
        public static string Of(string text, string language, string? term = null) =>
            language == "de" || text.Length < 2 || !char.IsLower(text[1]) || (term is not null && ProperStart.Contains((term, language)))
                ? text
                : string.Concat(text[..1].ToLowerInvariant(), text.AsSpan(1));
    }
}
