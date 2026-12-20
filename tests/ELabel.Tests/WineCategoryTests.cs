using ELabel.Localization;
using ELabel.Models;
using System.Text.Json;

namespace ELabel.Tests
{
    public class WineCategoryTests
    {
        private const string Source = "reg-1308-2013-annex-vii-ii";

        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly AnnexVii Annex = ReadAnnex();

        public static TheoryData<string> Categories => new(Annex.Categories);

        [Theory]
        [MemberData(nameof(Categories))]
        public void Every_language_shows_the_category_its_annex_vii_defines(string category)
        {
            int index = Annex.Categories.IndexOf(category);
            GlossaryTerm term = Embedded.Terms[category];

            Assert.Equal(Source, term.Source);
            Assert.Equal(24, term.Languages.Count);
            Assert.All(term.Languages, language =>
            {
                string expected = (Annex.Defined.GetValueOrDefault(language.Key) ?? Annex.Headings[language.Key])[index];
                Assert.Equal(expected, language.Value.OfficialText);
            });
        }

        [Theory]
        [InlineData(WineType.Sparkling, "sparkling wine")]
        [InlineData(WineType.Fortified, "liqueur wine")]
        [InlineData(WineType.White, null)]
        [InlineData(WineType.Red, null)]
        [InlineData(WineType.Rose, null)]
        [InlineData(WineType.Orange, null)]
        public void Only_a_category_of_annex_vii_takes_a_legal_name(WineType type, string? term)
        {
            Assert.Equal(term, WineCategoryTerms.GlossaryTerm(type));
        }

        [Fact]
        public void A_heading_that_is_not_a_nominative_singular_gives_way_to_the_defined_term()
        {
            Assert.Equal("Пенливи вина", Annex.Headings["bg"][1]);
            Assert.Equal("Пенливо вино", Embedded.FindOfficial("sparkling wine", "bg"));
            Assert.Equal("Vin licoros", Embedded.FindOfficial("liqueur wine", "ro"));
            Assert.Equal("Vinho espumante natural", Embedded.FindOfficial("sparkling wine", "pt"));
        }

        private static AnnexVii ReadAnnex()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-wine-categories.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;

            return new AnnexVii(
                root.GetProperty("categories").Deserialize<List<string>>()!,
                root.GetProperty("headings").Deserialize<Dictionary<string, string[]>>()!,
                root.GetProperty("defined").Deserialize<Dictionary<string, string[]>>()!);
        }

        private sealed record AnnexVii(List<string> Categories, Dictionary<string, string[]> Headings, Dictionary<string, string[]> Defined);
    }
}
