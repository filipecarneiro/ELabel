using ELabel.Models;

namespace ELabel.Localization
{
    /// <summary>
    /// The indications of Article 46 of Delegated Regulation (EU) 2019/33 that precede an operator's name.
    /// A producer who also bottles takes both, as Article 46(5) lets indications for one person be grouped.
    /// </summary>
    public static class OperatorTerms
    {
        public static IReadOnlyList<string> GlossaryTerms(FoodBusinessOperatorType type) =>
            type switch
            {
                FoodBusinessOperatorType.Bottler => ["bottled by"],
                FoodBusinessOperatorType.Packager => ["packaged by"],
                FoodBusinessOperatorType.Producer => ["produced by"],
                FoodBusinessOperatorType.Vendor => ["sold by"],
                FoodBusinessOperatorType.Importer => ["imported by"],
                FoodBusinessOperatorType.ProducerAndBottler => ["produced by", "bottled by"],
                _ => [],
            };

        /// <summary>The indications with the last word they all share kept only on the last one, as in "produced and bottled by".</summary>
        public static IReadOnlyList<string> ShareLastWord(IReadOnlyList<string> indications)
        {
            if (indications.Count < 2 || indications.Any(indication => !indication.Contains(' ')))
                return indications;

            string last = LastWord(indications[0]);

            if (indications.Any(indication => LastWord(indication) != last))
                return indications;

            return [.. indications.SkipLast(1).Select(indication => indication[..^last.Length].TrimEnd()), indications[^1]];
        }

        private static string LastWord(string indication) => indication[(indication.LastIndexOf(' ') + 1)..];
    }
}
