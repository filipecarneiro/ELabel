using ELabel.Localization;
using ELabel.Models;
using System.Text.Json;

namespace ELabel.Tests
{
    public class SugarContentTests
    {
        // The Annex III list each glossary term is picked from.
        private static readonly Dictionary<string, string> ListOfTerm = new()
        {
            ["brut nature"] = "sparkling: brut nature",
            ["extra brut"] = "sparkling: extra brut",
            ["brut"] = "sparkling: brut",
            ["extra dry"] = "sparkling: extra dry",
            ["dry (sparkling wine)"] = "sparkling: dry",
            ["medium dry (sparkling wine)"] = "sparkling: medium dry",
            ["sweet (sparkling wine)"] = "sparkling: sweet",
            ["dry"] = "other: dry",
            ["medium dry"] = "other: medium dry",
            ["medium sweet"] = "other: medium sweet",
            ["sweet"] = "other: sweet",
        };

        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly AnnexIii Annex = ReadAnnex();

        public static TheoryData<string> Terms => new(ListOfTerm.Keys);

        [Theory]
        [MemberData(nameof(Terms))]
        public void Every_language_shows_a_term_of_its_annex_iii_list(string term)
        {
            string list = ListOfTerm[term];

            Assert.All(Embedded.Terms[term].Languages, language =>
            {
                string[] listed = Annex.ListIn(language.Key, list);
                Assert.True(listed.Contains(language.Value.OfficialText), $"{language.Key} '{term}': '{language.Value.OfficialText}' is not in the {list} list");
            });
        }

        [Theory]
        [MemberData(nameof(Terms))]
        public void A_term_cites_the_part_of_annex_iii_it_comes_from(string term)
        {
            string part = ListOfTerm[term].StartsWith("sparkling") ? "reg-2019-33-annex-iii-a" : "reg-2019-33-annex-iii-b";

            Assert.Equal(part, Embedded.Terms[term].Source);
        }

        [Theory]
        [InlineData(WineSugarContent.Dry, WineType.Sparkling, "dry (sparkling wine)")]
        [InlineData(WineSugarContent.Dry, WineType.Red, "dry")]
        [InlineData(WineSugarContent.Dry, null, "dry")]
        [InlineData(WineSugarContent.Sweet, WineType.Sparkling, "sweet (sparkling wine)")]
        [InlineData(WineSugarContent.Brut, WineType.White, "brut")]
        [InlineData(WineSugarContent.MediumSweet, WineType.Sparkling, "medium sweet")]
        public void The_wine_type_picks_the_part_of_annex_iii(WineSugarContent sugarContent, WineType? type, string term)
        {
            Assert.Equal(term, SugarContentTerms.GlossaryTerm(sugarContent, type));
        }

        [Fact]
        public void Every_sugar_content_of_every_wine_has_a_term_in_the_glossary()
        {
            IEnumerable<WineType?> types = [null, .. Enum.GetValues<WineType>().Cast<WineType?>()];

            foreach (WineSugarContent sugarContent in Enum.GetValues<WineSugarContent>())
                foreach (WineType? type in types)
                    Assert.Contains(SugarContentTerms.GlossaryTerm(sugarContent, type), (IDictionary<string, GlossaryTerm>)Embedded.Terms.ToDictionary());
        }

        [Fact]
        public void A_language_version_spells_its_own_term_where_it_differs()
        {
            Assert.Equal("süß", Embedded.FindOfficial("sweet", "de"));
            Assert.Equal("ekstra brut", Embedded.FindOfficial("extra brut", "et"));
        }

        private static AnnexIii ReadAnnex()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-sugar-content.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;

            return new AnnexIii(
                root.GetProperty("terms").Deserialize<Dictionary<string, string[]>>()!,
                root.GetProperty("versions").Deserialize<Dictionary<string, Dictionary<string, string[]>>>()!);
        }

        // Every language version prints the English version's lists, except where 'versions' says otherwise.
        private sealed record AnnexIii(Dictionary<string, string[]> English, Dictionary<string, Dictionary<string, string[]>> Versions)
        {
            public string[] ListIn(string language, string list) =>
                Versions.GetValueOrDefault(language)?.GetValueOrDefault(list) ?? English[list];
        }
    }
}
