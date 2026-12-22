using ELabel.Models;

namespace ELabel.Localization
{
    /// <summary>
    /// The indication of Article 46 of Delegated Regulation (EU) 2019/33 that precedes an operator's name.
    /// A producer who also bottles takes both, grouped as Article 46(5) allows.
    /// </summary>
    public static class OperatorTerms
    {
        public static string? GlossaryTerm(FoodBusinessOperatorType type) =>
            type switch
            {
                FoodBusinessOperatorType.Bottler => "bottled by",
                FoodBusinessOperatorType.Packager => "packaged by",
                FoodBusinessOperatorType.Producer => "produced by",
                FoodBusinessOperatorType.Vendor => "sold by",
                FoodBusinessOperatorType.Importer => "imported by",
                FoodBusinessOperatorType.ProducerAndBottler => "produced and bottled by",
                FoodBusinessOperatorType.BottledFor => ContractBottling.ForTerm,
                _ => null,
            };
    }
}
