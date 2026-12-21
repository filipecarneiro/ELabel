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

            Assert.Equal(["fat", "saturates", "protein", "salt"], NegligibleNutrients.GlossaryTerms(wine, NegligibleNutrientsFormat.Statement));
        }

        [Fact]
        public void A_producer_who_keeps_the_table_replaces_no_nutrient()
        {
            NutritionInformation wine = new() { FatTotal = 0f, FatSaturates = 0f, CarbohydrateTotal = 0.1f, CarbohydrateSugar = 0.1f, Protein = 0f, Salt = 0f };

            Assert.Empty(NegligibleNutrients.GlossaryTerms(wine, NegligibleNutrientsFormat.Table));
        }

        [Fact]
        public void The_full_table_is_the_default()
        {
            Assert.Equal(NegligibleNutrientsFormat.Table, new Producer().NegligibleNutrients);
        }

        [Fact]
        public void A_value_at_the_tolerance_is_negligible_and_one_above_it_is_not()
        {
            NutritionInformation atTolerance = new() { FatTotal = 0.5f, FatSaturates = 0.1f, CarbohydrateTotal = 0.5f, CarbohydrateSugar = 0.5f, Protein = 0.5f, Salt = 0.0125f };
            NutritionInformation above = new() { FatTotal = 0.6f, FatSaturates = 0.2f, CarbohydrateTotal = 0.6f, CarbohydrateSugar = 0.6f, Protein = 0.6f, Salt = 0.02f };

            Assert.Equal(6, NegligibleNutrients.GlossaryTerms(atTolerance, NegligibleNutrientsFormat.Statement).Count);
            Assert.Empty(NegligibleNutrients.GlossaryTerms(above, NegligibleNutrientsFormat.Statement));
        }

        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly string[] AllNutrients = ["fat", "saturates", "carbohydrate", "sugars", "protein", "salt"];

        [Fact]
        public void Every_language_gives_the_statement_of_article_34_5_with_its_gap()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-negligible-amounts.json");
            JsonElement fixture = JsonDocument.Parse(File.ReadAllText(path)).RootElement;
            Dictionary<string, string> quotes = fixture.GetProperty("quote").Deserialize<Dictionary<string, string>>()!;
            GlossaryTerm entry = Embedded.Terms[NegligibleStatement.Term];

            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
            {
                Assert.Equal(quotes[language.Key], language.Value.OfficialText);
                Assert.Contains("…", language.Value.OfficialText);
                Assert.Null(language.Value.Note);
            });
        }

        [Fact]
        public void Every_language_whose_gap_declines_holds_each_nutrient_in_that_case()
        {
            Assert.All(NegligibleStatement.GapCase, gap => Assert.All(AllNutrients, nutrient =>
                Assert.NotNull(Embedded.Find(nutrient, gap.Key, new GlossaryForm(GrammaticalNumber.Invariable, gap.Value)))));
        }

        [Theory]
        [InlineData("en", new[] { "fat", "salt" }, "Contains negligible amounts of fat, salt.")]
        [InlineData("lt", new[] { "fat", "salt" }, "Sudėtyje yra labai mažas riebalų, druskos kiekis.")]
        [InlineData("hu", new[] { "fat", "salt" }, "Elhanyagolható mennyiségű zsírt, sót tartalmaz.")]
        [InlineData("fi", new[] { "saturates", "sugars" }, "sisältää vähäisiä määriä tyydyttynyttä rasvaa, sokereita.")]
        [InlineData("el", new[] { "protein" }, "Περιέχει αμελητέες ποσότητες των πρωτεϊνών.")]
        [InlineData("ro", new[] { "fat" }, "Conține cantități neglijabile de grăsimi.")]
        [InlineData("fr", new[] { "saturates", "salt" }, "Contient des quantités négligeables d’acides gras saturés, sel.")]
        [InlineData("fr", new[] { "fat" }, "Contient des quantités négligeables de matières grasses.")]
        public void The_label_fills_the_gap_with_the_nutrients_in_the_case_it_governs(string language, string[] nutrients, string statement)
        {
            Assert.Equal(statement, NegligibleStatement.Compose(Embedded, nutrients, language));
        }
    }
}
