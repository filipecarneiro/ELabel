using ELabel.Localization;
using System.Text.Json;

namespace ELabel.Tests
{
    public class SucroseTests
    {
        private const string Source = "reg-2019-934-annex-ii-a";

        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly AnnexIIA Annex = ReadAnnex();

        [Theory]
        [InlineData("sucrose")]
        [InlineData("sugar")]
        public void Every_language_shows_the_word_annex_ii_uses_or_its_nominative(string term)
        {
            GlossaryTerm entry = Embedded.Terms[term];

            Assert.Equal(Source, entry.Source);
            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
                Assert.Equal(Annex.Nominative.GetValueOrDefault(language.Key, Annex.Versions[language.Key]), language.Value.OfficialText));
        }

        [Fact]
        public void A_nominative_quotes_the_declined_word_of_the_law_in_its_note()
        {
            Assert.All(Annex.Nominative, nominative =>
                Assert.Contains($"'{Annex.Versions[nominative.Key]}'", Embedded.Terms["sucrose"].Languages[nominative.Key].Note));
        }

        [Fact]
        public void Only_the_nominatives_and_irish_carry_a_note()
        {
            IEnumerable<string> noted = Embedded.Terms["sucrose"].Languages.Where(language => language.Value.Note is not null).Select(language => language.Key);

            Assert.Equal(Annex.Nominative.Keys.Append("ga").Order(), noted.Order());
        }

        [Theory]
        [InlineData("Sucrose", "pt", "sacarose")]
        [InlineData("Sucrose", "de", "Saccharose")]
        [InlineData("Sugar", "pl", "sacharoza")]
        [InlineData("Sugar", "fi", "sakkaroosi")]
        [InlineData("sugar", "en", "sucrose")]
        public void Sucrose_and_sugar_take_the_name_annex_ii_gives_sucrose(string ingredientName, string language, string official)
        {
            Assert.Equal(official, Embedded.FindIngredientName(ingredientName, language));
        }

        private static AnnexIIA ReadAnnex()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-sucrose.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;

            return new AnnexIIA(
                root.GetProperty("versions").Deserialize<Dictionary<string, string>>()!,
                root.GetProperty("nominative").Deserialize<Dictionary<string, string>>()!);
        }

        private sealed record AnnexIIA(Dictionary<string, string> Versions, Dictionary<string, string> Nominative);
    }
}
