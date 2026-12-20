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
        public void Every_language_heads_the_table_with_the_title_of_section_3()
        {
            Dictionary<string, string> headings = Fixture().GetProperty("heading").Deserialize<Dictionary<string, string>>()!;
            GlossaryTerm entry = Glossary.LoadEmbedded().Terms["nutrition declaration"];

            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language => Assert.Equal(headings[language.Key], language.Value.OfficialText));
        }

        [Fact]
        public void The_caption_is_read_from_the_title_of_article_32_and_a_rebuilt_one_carries_a_note()
        {
            JsonElement fixture = Fixture();
            Dictionary<string, string> titles = fixture.GetProperty("title").Deserialize<Dictionary<string, string>>()!;
            Dictionary<string, string> phrases = fixture.GetProperty("phrase").Deserialize<Dictionary<string, string>>()!;
            GlossaryTerm entry = Glossary.LoadEmbedded().Terms["per 100 ml"];

            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
            {
                Assert.Equal(phrases[language.Key], language.Value.OfficialText);
                Assert.Equal(!titles[language.Key].Contains(phrases[language.Key], StringComparison.Ordinal), language.Value.Note is not null);
            });
        }
    }
}
