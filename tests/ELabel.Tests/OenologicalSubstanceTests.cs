using ELabel.Localization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ELabel.Tests
{
    public partial class OenologicalSubstanceTests
    {
        private const string Source = "reg-2019-934-annex-i-a-table-2";

        // The row of Table 2 each glossary term, named as the seed names the ingredient, is read from.
        private static readonly Dictionary<string, string> RowOfTerm = new()
        {
            ["tartaric acid"] = "1.1",
            ["malic acid"] = "1.2",
            ["lactic acid"] = "1.3",
            ["calcium sulphate"] = "1.8",
            ["citric acid"] = "6.3",
            ["potassium sorbate"] = "2.4",
            ["ascorbic acid"] = "2.6",
            ["dimethyldicarbonate"] = "2.7",
            ["metatartaric acid"] = "6.7",
            ["gum arabic"] = "6.8",
            ["yeast mannoproteins"] = "6.10",
            ["carboxymethylcellulose"] = "6.11",
            ["potassium polyaspartate"] = "6.13",
            ["fumaric acid"] = "6.14",
            ["carbon dioxide"] = "8.3",
            ["aleppo pine resin"] = "11.1",
            ["caramel"] = "11.3",
        };

        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly Dictionary<string, Dictionary<string, string>> Rows = ReadRows();

        public static TheoryData<string> Terms => new(RowOfTerm.Keys);

        [Theory]
        [MemberData(nameof(Terms))]
        public void Every_language_shows_its_row_of_table_2_as_running_text_without_a_trailing_qualifier(string term)
        {
            GlossaryTerm entry = Embedded.Terms[term];

            Assert.Equal(Source, entry.Source);
            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
            {
                string row = RunningText.Of(Rows[language.Key][RowOfTerm[term]], language.Key, term);
                string official = language.Value.OfficialText;

                Assert.StartsWith(official, row);
                Assert.Matches(TrailingQualifier(), row[official.Length..]);
            });
        }

        [Fact]
        public void Citric_acid_has_one_name_as_acidity_regulator_and_as_stabiliser()
        {
            Assert.All(Rows, language => Assert.Equal(language.Value["1.10"], language.Value["6.3"]));
        }

        [Theory]
        [InlineData("Tartaric acid", "en", "tartaric acid")]
        [InlineData("Tartaric acid", "pt", "ácido L-(+)-tartárico")]
        [InlineData("Tartaric acid", "es", "ácido tartárico")]
        [InlineData("Dimethyldicarbonate", "pt", "dicarbonato dimetílico")]
        [InlineData("Malic acid", "ga", "aigéad malach")]
        [InlineData("Ascorbic acid", "en", "L ascorbic acid")]
        [InlineData("Caramel", "en", "plain caramel")]
        [InlineData("Aleppo pine resin", "en", "Aleppo pine resin")]
        [InlineData(" gum arabic ", "de", "Gummi arabicum")]
        public void An_oenological_substance_takes_the_name_table_2_gives_it(string ingredientName, string language, string official)
        {
            Assert.Equal(official, Embedded.FindIngredientName(ingredientName, language));
        }

        // Empty, or one bracketed qualifier or abbreviation; the Irish row 1.2 is cut off before its closing bracket.
        [GeneratedRegex(@"^(|\s*[(\[].*[)\]]?)$")]
        private static partial Regex TrailingQualifier();

        private static Dictionary<string, Dictionary<string, string>> ReadRows()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-oenological-substances.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

            return document.RootElement.GetProperty("rows").Deserialize<Dictionary<string, Dictionary<string, string>>>()!;
        }
    }
}
