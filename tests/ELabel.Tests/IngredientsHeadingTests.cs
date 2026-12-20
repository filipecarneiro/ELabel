using ELabel.Localization;
using System.Text.Json;

namespace ELabel.Tests
{
    public class IngredientsHeadingTests
    {
        [Fact]
        public void Every_language_heads_the_list_with_the_word_article_18_quotes()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-ingredients-heading.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            Dictionary<string, string> versions = document.RootElement.GetProperty("versions").Deserialize<Dictionary<string, string>>()!;
            GlossaryTerm entry = Glossary.LoadEmbedded().Terms["ingredients"];

            Assert.Equal("reg-1169-2011-art-18-1", entry.Source);
            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
            {
                Assert.Equal(versions[language.Key], language.Value.OfficialText);
                Assert.Null(language.Value.Note);
            });
        }
    }
}
