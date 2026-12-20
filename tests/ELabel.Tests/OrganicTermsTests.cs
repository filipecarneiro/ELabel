using ELabel.Localization;
using System.Text.Json;

namespace ELabel.Tests
{
    public class OrganicTermsTests
    {
        [Fact]
        public void Every_language_names_organic_with_its_first_term_of_annex_iv()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-organic-terms.json");
            Dictionary<string, string[]> terms = JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("terms").Deserialize<Dictionary<string, string[]>>()!;
            GlossaryTerm entry = Glossary.LoadEmbedded().Terms["organic"];

            Assert.Equal("reg-2018-848-annex-iv", entry.Source);
            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language => Assert.Equal(terms[language.Key][0], language.Value.OfficialText));
        }
    }
}
