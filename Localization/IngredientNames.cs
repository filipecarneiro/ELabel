namespace ELabel.Localization
{
    /// <summary>
    /// The official name of an ingredient the law names, keyed by its English official wording in any letter case.
    /// Only terms from ingredient sources count, so an ingredient named like a sugar content term is not renamed.
    /// </summary>
    public static class IngredientNames
    {
        public static readonly IReadOnlySet<string> Sources = new HashSet<string>
        {
            "reg-2019-33-annex-i-a",
        };

        public static string? FindIngredientName(this IGlossary glossary, string ingredientName, string language)
        {
            GlossaryTerm? term = glossary.FindTerm(ingredientName.Trim().ToLowerInvariant());

            return term is not null && Sources.Contains(term.Source)
                ? term.Languages.GetValueOrDefault(language)?.OfficialText
                : null;
        }
    }
}
