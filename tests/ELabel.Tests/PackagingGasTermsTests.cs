using ELabel.Localization;
using ELabel.Models;
using System.Text.Json;

namespace ELabel.Tests
{
    public class PackagingGasTermsTests
    {
        private const string Source = "reg-2019-33-art-48a-6";

        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly Article48a6 Paragraph = ReadParagraph();

        public static TheoryData<string> Terms => new(Paragraph.Terms);

        [Theory]
        [MemberData(nameof(Terms))]
        public void Every_language_shows_the_particular_article_48a_6_quotes(string term)
        {
            int index = Paragraph.Terms.IndexOf(term);
            GlossaryTerm entry = Embedded.Terms[term];

            Assert.Equal(Source, entry.Source);
            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
                Assert.Equal(Paragraph.Versions[language.Value.Note is null ? language.Key : "en"][index], language.Value.OfficialText));
        }

        [Fact]
        public void Only_irish_borrows_a_particular_since_2019_33_has_no_irish_version()
        {
            Assert.All(Paragraph.Terms, term =>
                Assert.Equal(["ga"], Embedded.Terms[term].Languages.Where(language => language.Value.Note is not null).Select(language => language.Key)));
        }

        [Fact]
        public void Every_packaging_gas_choice_but_none_names_a_particular_the_glossary_holds()
        {
            Assert.Null(PackagingGasTerms.GlossaryTerm(PackagingGases.None));
            Assert.All(Enum.GetValues<PackagingGases>().Where(gases => gases != PackagingGases.None), gases =>
                Assert.Equal(Source, Embedded.Terms[PackagingGasTerms.GlossaryTerm(gases)!].Source));
        }

        private static Article48a6 ReadParagraph()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-packaging-gases.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;

            return new Article48a6(
                root.GetProperty("terms").Deserialize<List<string>>()!,
                root.GetProperty("versions").Deserialize<Dictionary<string, string[]>>()!);
        }

        private sealed record Article48a6(List<string> Terms, Dictionary<string, string[]> Versions);
    }
}
