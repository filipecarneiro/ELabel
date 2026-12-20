using ELabel.Localization;
using System.Text.Json;

namespace ELabel.Tests
{
    public class RawMaterialTests
    {
        private const string Source = "reg-2019-33-art-48a";

        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly Article48a Article = ReadArticle();

        public static TheoryData<string> Terms => new(Article.Terms);

        [Theory]
        [MemberData(nameof(Terms))]
        public void Every_language_shows_the_term_article_48a_quotes(string term)
        {
            int index = Article.Terms.IndexOf(term);
            GlossaryTerm entry = Embedded.Terms[term];

            Assert.Equal(Source, entry.Source);
            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
            {
                string version = language.Value.Note is null ? language.Key : "en";
                Assert.Equal(Article.Versions[version][index], language.Value.OfficialText);
            });
        }

        [Fact]
        public void Only_irish_borrows_a_term_since_2019_33_has_no_irish_version()
        {
            Assert.All(Article.Terms, term =>
                Assert.Equal(["ga"], Embedded.Terms[term].Languages.Where(language => language.Value.Note is not null).Select(language => language.Key)));
        }

        [Theory]
        [InlineData("Grapes", "pt", "uvas")]
        [InlineData("Concentrated grape must", "mt", "most tal-għeneb ikkonċentrat")]
        [InlineData("Tirage liqueur", "de", "Fülldosage")]
        [InlineData("Expedition liqueur", "et", "dosage’i segu")]
        [InlineData("Expedition liqueur", "el", "liqueur d’expédition")]
        public void A_raw_material_takes_the_name_article_48a_gives_it(string ingredientName, string language, string official)
        {
            Assert.Equal(official, Embedded.FindIngredientName(ingredientName, language));
        }

        private static Article48a ReadArticle()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-raw-materials.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;

            return new Article48a(
                root.GetProperty("terms").Deserialize<List<string>>()!,
                root.GetProperty("versions").Deserialize<Dictionary<string, string[]>>()!);
        }

        private sealed record Article48a(List<string> Terms, Dictionary<string, string[]> Versions);
    }
}
