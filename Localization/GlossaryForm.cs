using System.Text.RegularExpressions;

namespace ELabel.Localization
{
    public enum GrammaticalNumber
    {
        Singular,
        Plural,

        /// <summary>A term the label never inflects for number, such as a nutrient.</summary>
        Invariable
    }

    /// <summary>
    /// A grammatical form of a glossary term. Its key is "plural" in the nominative and "genitive.plural" in any other case.
    /// </summary>
    public readonly partial record struct GlossaryForm(GrammaticalNumber Number, string Case = GlossaryForm.Nominative)
    {
        public const string Nominative = "nominative";

        public static GlossaryForm Singular => new(GrammaticalNumber.Singular);

        public static GlossaryForm Plural => new(GrammaticalNumber.Plural);

        public static GlossaryForm Invariable => new(GrammaticalNumber.Invariable);

        public string Key => Case == Nominative ? NumberKey(Number) : $"{Case}.{NumberKey(Number)}";

        public static GlossaryForm Parse(string key)
        {
            Match match = KeyPattern().Match(key);
            if (!match.Success)
                throw new FormatException($"'{key}' is not a glossary form: expected '<number>' or '<case>.<number>', number singular, plural or invariable.");

            GrammaticalNumber number = Enum.Parse<GrammaticalNumber>(match.Groups["number"].Value, ignoreCase: true);
            string grammaticalCase = match.Groups["case"].Success ? match.Groups["case"].Value : Nominative;

            return new GlossaryForm(number, grammaticalCase);
        }

        public override string ToString() => Key;

        private static string NumberKey(GrammaticalNumber number) => number.ToString().ToLowerInvariant();

        [GeneratedRegex(@"^(?:(?<case>[a-z]+)\.)?(?<number>singular|plural|invariable)$")]
        private static partial Regex KeyPattern();
    }
}
