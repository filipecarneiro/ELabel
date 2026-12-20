using System.Text.RegularExpressions;

namespace ELabel.Localization
{
    public enum GrammaticalNumber
    {
        Singular,
        Plural
    }

    /// <summary>
    /// A grammatical form of a glossary term. Its key is "plural" in the nominative and "genitive.plural" in any other case.
    /// </summary>
    public readonly partial record struct GlossaryForm(GrammaticalNumber Number, string Case = GlossaryForm.Nominative)
    {
        public const string Nominative = "nominative";

        public static GlossaryForm Singular => new(GrammaticalNumber.Singular);

        public static GlossaryForm Plural => new(GrammaticalNumber.Plural);

        public string Key => Case == Nominative ? NumberKey(Number) : $"{Case}.{NumberKey(Number)}";

        public static GlossaryForm Parse(string key)
        {
            Match match = KeyPattern().Match(key);
            if (!match.Success)
                throw new FormatException($"'{key}' is not a glossary form: expected '<number>' or '<case>.<number>', number singular or plural.");

            GrammaticalNumber number = match.Groups["number"].Value == "plural" ? GrammaticalNumber.Plural : GrammaticalNumber.Singular;
            string grammaticalCase = match.Groups["case"].Success ? match.Groups["case"].Value : Nominative;

            return new GlossaryForm(number, grammaticalCase);
        }

        public override string ToString() => Key;

        private static string NumberKey(GrammaticalNumber number) => number == GrammaticalNumber.Plural ? "plural" : "singular";

        [GeneratedRegex(@"^(?:(?<case>[a-z]+)\.)?(?<number>singular|plural)$")]
        private static partial Regex KeyPattern();
    }
}
