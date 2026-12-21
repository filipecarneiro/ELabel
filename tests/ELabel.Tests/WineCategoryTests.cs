using ELabel.Extensions;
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

        public static TheoryData<WineCategory> Values => new(Enum.GetValues<WineCategory>());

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
                string expected = Annex.Defined.GetValueOrDefault(language.Key)?[index] ?? Annex.Headings[language.Key][index];
                Assert.Equal(expected, language.Value.OfficialText);
            });
        }

        [Fact]
        public void Every_category_article_119_rules_is_in_the_annex_reading_in_its_order()
        {
            Assert.Equal(Annex.Categories, Enum.GetValues<WineCategory>().Select(WineCategoryTerms.GlossaryTerm));
        }

        [Theory]
        [MemberData(nameof(Values))]
        public void A_category_is_named_by_the_heading_of_its_point(WineCategory category)
        {
            int index = Annex.Categories.IndexOf(WineCategoryTerms.GlossaryTerm(category));

            Assert.Equal(EnumHelper.GetDisplayName(category), Annex.Headings["en"][index]);
        }

        [Fact]
        public void A_heading_that_is_not_a_nominative_singular_gives_way_to_the_term_the_act_uses()
        {
            Assert.Equal("Пенливи вина", Annex.Headings["bg"][3]);
            Assert.Equal("Пенливо вино", Embedded.FindOfficial("sparkling wine", "bg"));
            Assert.Equal("Vin licoros", Embedded.FindOfficial("liqueur wine", "ro"));
            Assert.Equal("Vinho espumante natural", Embedded.FindOfficial("sparkling wine", "pt"));
            Assert.Equal("Mošt", Embedded.FindOfficial("grape must", "hr"));
            Assert.Equal("Fíon súilíneach ar ardchaighdeán", Embedded.FindOfficial("quality sparkling wine", "ga"));
        }

        [Fact]
        public void The_category_concentrated_grape_must_keeps_apart_from_the_ingredient()
        {
            Assert.Equal("Mosto de uvas concentrado", Embedded.FindOfficial("concentrated grape must (category)", "pt"));
            Assert.Equal("mosto de uvas concentrado", Embedded.FindOfficial("concentrated grape must", "pt"));
        }

        private static AnnexVii ReadAnnex()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-wine-categories.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;

            return new AnnexVii(
                root.GetProperty("categories").Deserialize<List<string>>()!,
                root.GetProperty("headings").Deserialize<Dictionary<string, string[]>>()!,
                root.GetProperty("defined").Deserialize<Dictionary<string, string?[]>>()!);
        }

        private sealed record AnnexVii(List<string> Categories, Dictionary<string, string[]> Headings, Dictionary<string, string?[]> Defined);
    }
}
