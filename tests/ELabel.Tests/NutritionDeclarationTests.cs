using ELabel.Localization;
using System.Text.Json;

namespace ELabel.Tests
{
    public class NutritionDeclarationTests
    {
        // Positions in the Annex XV rows; an "of which" row is joined to the nutrient it introduces.
        private static readonly Dictionary<string, int[]> RowsOfTerm = new()
        {
            ["energy"] = [0],
            ["fat"] = [1],
            ["of which saturates"] = [2, 3],
            ["carbohydrate"] = [6],
            ["of which sugars"] = [7, 8],
            ["protein"] = [12],
            ["salt"] = [13],
        };

        private static readonly Dictionary<string, string[]> Rows = ReadRows();

        public static TheoryData<string> Languages => new(Rows.Keys);

        [Theory]
        [MemberData(nameof(Languages))]
        public void The_table_names_each_nutrient_as_annex_xv_does(string language)
        {
            Glossary glossary = Glossary.LoadEmbedded();

            foreach ((string term, int[] rows) in RowsOfTerm)
            {
                string official = RunningText.Of(FirstWording.Of(string.Join(' ', rows.Select(row => Clean(Rows[language][row])))), language);
                Assert.True(glossary.FindOfficial(term, language) == official, $"{language} '{term}': shows '{glossary.FindOfficial(term, language)}', the law says '{official}'");
            }
        }

        [Fact]
        public void The_annex_keeps_its_order_in_every_language()
        {
            Assert.All(Rows, language => Assert.Equal(15, language.Value.Length));
            Assert.All(Rows, language => Assert.StartsWith("—", language.Value[3]));
            Assert.All(Rows, language => Assert.StartsWith("—", language.Value[8]));
        }

        [Fact]
        public void A_nutrient_declines_only_in_the_case_the_statement_of_article_34_5_governs()
        {
            Glossary glossary = Glossary.LoadEmbedded();

            Assert.All(RowsOfTerm.Keys, term => Assert.All(glossary.Terms[term].Languages, language =>
            {
                GlossaryForm[] expected = NegligibleStatement.GapCase.TryGetValue(language.Key, out string? gapCase) && Is34_5Nutrient(term)
                    ? [GlossaryForm.Invariable, new GlossaryForm(GrammaticalNumber.Invariable, gapCase)]
                    : [GlossaryForm.Invariable];

                Assert.Equal(GlossaryForm.Invariable, language.Value.Official);
                Assert.Equal(expected.Select(form => form.Key).Order(), language.Value.Forms.Keys.Select(form => form.Key).Order());
            }));
        }

        private static bool Is34_5Nutrient(string term) => term is "fat" or "saturates" or "carbohydrate" or "sugars" or "protein" or "salt";

        // The layout dash and the colon or comma that end a row are typography of the Annex table, not words.
        private static string Clean(string row) => row.Trim().TrimStart('—').Trim().TrimEnd(',', ';', ':').Trim();

        private static Dictionary<string, string[]> ReadRows()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-nutrition-declaration.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

            return document.RootElement.GetProperty("rows").Deserialize<Dictionary<string, string[]>>()!;
        }
    }
}
