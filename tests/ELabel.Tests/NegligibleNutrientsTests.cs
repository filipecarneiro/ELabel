using ELabel.Localization;
using ELabel.Models;
using System.Text.Json;

namespace ELabel.Tests
{
    public class NegligibleNutrientsTests
    {
        [Fact]
        public void A_dry_wine_lists_what_rounds_to_nothing_in_the_order_of_annex_xv()
        {
            NutritionInformation wine = new() { FatTotal = 0f, FatSaturates = 0f, CarbohydrateTotal = 2.6f, CarbohydrateSugar = 0.6f, Protein = 0.1f, Salt = 0.01f };

            Assert.Equal(["fat", "saturates", "protein", "salt"], NegligibleNutrients.GlossaryTerms(wine));
        }

        [Fact]
        public void A_value_at_the_tolerance_is_negligible_and_one_above_it_is_not()
        {
            NutritionInformation atTolerance = new() { FatTotal = 0.5f, FatSaturates = 0.1f, CarbohydrateTotal = 0.5f, CarbohydrateSugar = 0.5f, Protein = 0.5f, Salt = 0.0125f };
            NutritionInformation above = new() { FatTotal = 0.6f, FatSaturates = 0.2f, CarbohydrateTotal = 0.6f, CarbohydrateSugar = 0.6f, Protein = 0.6f, Salt = 0.02f };

            Assert.Equal(6, NegligibleNutrients.GlossaryTerms(atTolerance).Count);
            Assert.Empty(NegligibleNutrients.GlossaryTerms(above));
        }

        [Fact]
        public void Every_language_leads_with_the_statement_of_article_34_5()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-negligible-amounts.json");
            JsonElement fixture = JsonDocument.Parse(File.ReadAllText(path)).RootElement;
            Dictionary<string, string> quotes = fixture.GetProperty("quote").Deserialize<Dictionary<string, string>>()!;
            Dictionary<string, string> leads = fixture.GetProperty("lead").Deserialize<Dictionary<string, string>>()!;
            GlossaryTerm entry = Glossary.LoadEmbedded().Terms["contains negligible amounts of"];

            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
            {
                Assert.Equal(leads[language.Key], language.Value.OfficialText);
                Assert.Equal(!quotes[language.Key].StartsWith(leads[language.Key], StringComparison.Ordinal), language.Value.Note is not null);
            });
            Assert.Equal(["ga", "hu", "lt"], entry.Languages.Where(language => language.Value.Note is not null).Select(language => language.Key).Order());
        }
    }
}
