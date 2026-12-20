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
    }
}
