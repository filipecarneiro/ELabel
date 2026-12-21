using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace ELabel.Localization
{
    /// <summary>
    /// The statement of Article 34(5) of Regulation (EU) No 1169/2011, with its gap filled by the negligible nutrients.
    /// </summary>
    public static partial class NegligibleStatement
    {
        public const string Term = "contains negligible amounts of";

        // The case the gap governs where it is not the nominative; the glossary holds each nutrient in it.
        public static readonly FrozenDictionary<string, string> GapCase = new Dictionary<string, string>
        {
            ["cs"] = "genitive",
            ["de"] = "dative",
            ["el"] = "genitive",
            ["et"] = "partitive",
            ["fi"] = "partitive",
            ["ga"] = "genitive",
            ["hr"] = "genitive",
            ["hu"] = "accusative",
            ["lt"] = "genitive",
            ["lv"] = "genitive",
            ["pl"] = "genitive",
            ["sk"] = "genitive",
            ["sl"] = "genitive",
        }.ToFrozenDictionary();

        /// <exception cref="KeyNotFoundException">The glossary lacks the statement or a nutrient in the case of the gap.</exception>
        public static string Compose(IGlossary glossary, IEnumerable<string> nutrients, string language)
        {
            GlossaryForm form = new(GrammaticalNumber.Invariable, GapCase.GetValueOrDefault(language, GlossaryForm.Nominative));
            string list = string.Join(", ", nutrients.Select(nutrient => glossary.Find(nutrient, language, form)
                ?? throw new KeyNotFoundException($"The glossary lacks '{nutrient}' in '{language}' as {form}.")));

            string statement = Gap().Replace(glossary.GetOfficial(Term, language), " " + list.Replace("$", "$$"), 1);

            // French elides "de" before a vowel, as in "d’acides gras saturés".
            if (language == "fr")
                statement = ElidedDe().Replace(statement, "d’$1");

            return statement.EndsWith('.') ? statement : statement + ".";
        }

        // The ellipsis, with the space before it that some languages leave out ("ilości…"),
        // and a case ending attached to it, as the Hungarian "…-t", which the declined forms already carry.
        [GeneratedRegex(@"\s*…(?:-\p{L}+)?")]
        private static partial Regex Gap();

        [GeneratedRegex(@"\bde ([aeiouyéèêàâîôû])")]
        private static partial Regex ElidedDe();
    }
}
