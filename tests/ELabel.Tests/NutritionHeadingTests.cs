using ELabel.Localization;
using System.Text.Json;

namespace ELabel.Tests
{
    public class NutritionHeadingTests
    {
        private static JsonElement Fixture()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-nutrition-heading.json");
            return JsonDocument.Parse(File.ReadAllText(path)).RootElement;
        }

        [Fact]
        public void Every_language_keeps_the_title_of_section_3_as_running_text_writes_it()
        {
            Dictionary<string, string> headings = Fixture().GetProperty("heading").Deserialize<Dictionary<string, string>>()!;
            GlossaryTerm entry = Glossary.LoadEmbedded().Terms["nutrition declaration"];

            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
            {
                string heading = headings[language.Key];
                string runningText = language.Key == "de" ? heading : string.Concat(heading[..1].ToLowerInvariant(), heading.AsSpan(1));
                Assert.Equal(runningText, language.Value.OfficialText);
            });
        }

        [Fact]
        public void The_caption_is_read_from_the_title_of_article_32_and_a_rebuilt_one_carries_a_note()
        {
            JsonElement fixture = Fixture();
            Dictionary<string, string> titles = fixture.GetProperty("title").Deserialize<Dictionary<string, string>>()!;
            Dictionary<string, string> phrases = fixture.GetProperty("phrase").Deserialize<Dictionary<string, string>>()!;
            GlossaryTerm entry = Glossary.LoadEmbedded().Terms["per 100 ml"];

            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages.Where(language => language.Key != "fi"), language =>
            {
                Assert.Equal(phrases[language.Key], language.Value.OfficialText);
                Assert.Equal(!titles[language.Key].Contains(phrases[language.Key], StringComparison.Ordinal), language.Value.Note is not null);
            });
        }

        [Fact]
        public void Finnish_abbreviates_the_unit_the_title_of_article_32_writes_in_full()
        {
            GlossaryEntry finnish = Glossary.LoadEmbedded().Terms["per 100 ml"].Languages["fi"];

            Assert.Equal("100 ml:aa kohti", finnish.OfficialText);
            Assert.Contains("100:aa millilitraa kohti", finnish.Note);
        }
    }
}
