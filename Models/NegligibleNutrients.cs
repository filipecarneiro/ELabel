namespace ELabel.Models
{
    /// <summary>
    /// The nutrients Article 34(5) of Regulation (EU) No 1169/2011 lets the label replace with one statement when negligible.
    /// </summary>
    public static class NegligibleNutrients
    {
        // At or below these the label shows '0' or '<' the value, after the Commission's guidance on tolerances.
        public const float Fat = 0.5f;
        public const float Saturates = 0.1f;
        public const float Carbohydrate = 0.5f;
        public const float Sugars = 0.5f;
        public const float Protein = 0.5f;
        public const float Salt = 0.0125f;

        /// <summary>
        /// The glossary terms of the negligible nutrients the statement replaces, in the order of Annex XV, judged per 100 ml;
        /// none when the producer keeps the full table.
        /// </summary>
        public static IReadOnlyList<string> GlossaryTerms(NutritionInformation per100Millilitres, NegligibleNutrientsFormat format)
        {
            if (format == NegligibleNutrientsFormat.Table)
                return [];

            (string Term, float Value, float Tolerance)[] nutrients =
            [
                ("fat", per100Millilitres.FatTotal, Fat),
                ("saturates", per100Millilitres.FatSaturates, Saturates),
                ("carbohydrate", per100Millilitres.CarbohydrateTotal, Carbohydrate),
                ("sugars", per100Millilitres.CarbohydrateSugar, Sugars),
                ("protein", per100Millilitres.Protein, Protein),
                ("salt", per100Millilitres.Salt, Salt),
            ];

            return nutrients.Where(nutrient => nutrient.Value <= nutrient.Tolerance).Select(nutrient => nutrient.Term).ToArray();
        }
    }
}
