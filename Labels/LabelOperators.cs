using ELabel.Localization;
using ELabel.Models;
using ELabel.ViewModels;

namespace ELabel.Labels
{
    /// <summary>
    /// The operator blocks of a label, for the page and the PDF alike: the food business operator of Article 46 of Delegated Regulation (EU) 2019/33,
    /// then the manufacturer or importer of Regulation (EU) 2025/40. When both are the same company, one block carries both headings,
    /// so neither indication replaces the other (Article 15(7)) and the contact is not repeated.
    /// </summary>
    public static class LabelOperators
    {
        public static IReadOnlyList<LabelContact> Blocks(LabelDto label, IGlossary glossary, Func<string, string> translate, ICountryNames countryNames, string language)
        {
            List<LabelContact> blocks = [];
            FoodBusinessOperator? foodBusinessOperator = label.FoodBusinessOperator;
            PackagingOperator? packagingOperator = label.PackagingOperator;
            string? packagingTerm = packagingOperator is not null && packagingOperator.IsShown() && PackagingOperatorTerms.GlossaryTerm(packagingOperator.Role) is string term
                ? glossary.GetOfficial(term, language)
                : null;
            bool shared = packagingTerm is not null && packagingOperator!.SameAsOperator && foodBusinessOperator is not null;

            if (foodBusinessOperator is not null)
            {
                LabelContact contact = new([], foodBusinessOperator.Name, foodBusinessOperator.Address, foodBusinessOperator.Contact)
                {
                    TradeName = shared ? packagingOperator!.TradeName : null,
                    Code = foodBusinessOperator.Code,
                    Place = Place(foodBusinessOperator, translate, countryNames, language),
                    Bottler = Bottler(foodBusinessOperator),
                };
                List<string> headings = [];
                if (contact.HasNameOrAddress && Indication(foodBusinessOperator, glossary, language) is string indication)
                    headings.Add(indication);
                if (shared)
                    headings.Add(packagingTerm!);
                blocks.Add(contact with { Headings = headings });
            }

            if (packagingTerm is not null && !shared)
                blocks.Add(new LabelContact([packagingTerm], packagingOperator!.Name, packagingOperator.Address, packagingOperator.Contact) { TradeName = packagingOperator.TradeName });

            return blocks;
        }

        private static string? Indication(FoodBusinessOperator foodBusinessOperator, IGlossary glossary, string language) =>
            foodBusinessOperator.IsBottledFor()
                ? ContractBottling.Compose(glossary, language, foodBusinessOperator.Name, foodBusinessOperator.BottlerName)
                : OperatorTerms.GlossaryTerm(foodBusinessOperator.Type) is string term ? glossary.GetOfficial(term, language) : null;

        private static LabelContact? Bottler(FoodBusinessOperator foodBusinessOperator) =>
            foodBusinessOperator.IsBottledFor() && !string.IsNullOrWhiteSpace(foodBusinessOperator.BottlerName)
                ? new LabelContact([], foodBusinessOperator.BottlerName, foodBusinessOperator.BottlerAddress, null)
                : null;

        private static string? Place(FoodBusinessOperator foodBusinessOperator, Func<string, string> translate, ICountryNames countryNames, string language)
        {
            if (string.IsNullOrWhiteSpace(foodBusinessOperator.BottlingPlace))
                return null;

            string place = foodBusinessOperator.BottlingPlace.Trim();
            if (!string.IsNullOrWhiteSpace(foodBusinessOperator.BottlingCountry))
                place += ", " + (countryNames.Find(foodBusinessOperator.BottlingCountry, language) ?? foodBusinessOperator.BottlingCountry);

            string introduction = translate(foodBusinessOperator.Type == FoodBusinessOperatorType.Packager ? "Place of packaging" : "Place of bottling");
            return introduction + Punctuation.Colon(language) + place;
        }
    }
}
