using ELabel.Localization;
using ELabel.Models;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ELabel.Tests
{
    public class OperatorTermsTests
    {
        private const string Source = "reg-2019-33-art-46";

        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly Article46 Article = ReadArticle();

        public static TheoryData<string> Terms => new(Article.Terms);

        [Theory]
        [MemberData(nameof(Terms))]
        public void Every_language_shows_the_indication_article_46_quotes_without_its_placeholder(string term)
        {
            int index = Article.Terms.IndexOf(term);
            GlossaryTerm entry = Embedded.Terms[term];

            Assert.Equal(Source, entry.Source);
            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
            {
                string quoted = Article.Versions[language.Value.Note is null ? language.Key : "en"][index];
                Assert.Equal(Regex.Replace(quoted, @"\s*(\(…\)|\[…\]|\(\.\.\))\s*$", "").TrimEnd(':', ' '), language.Value.OfficialText);
            });
        }

        [Fact]
        public void Only_irish_borrows_an_indication_since_2019_33_has_no_irish_version()
        {
            Assert.All(Article.Terms, term =>
                Assert.Equal(["ga"], Embedded.Terms[term].Languages.Where(language => language.Value.Note is not null).Select(language => language.Key)));
        }

        [Fact]
        public void Every_operator_type_but_none_names_indications_the_glossary_holds()
        {
            Assert.Empty(OperatorTerms.GlossaryTerms(FoodBusinessOperatorType.None));
            Assert.All(Enum.GetValues<FoodBusinessOperatorType>().Where(type => type != FoodBusinessOperatorType.None), type =>
            {
                Assert.NotEmpty(OperatorTerms.GlossaryTerms(type));
                Assert.All(OperatorTerms.GlossaryTerms(type), term => Assert.Equal(Source, Embedded.Terms[term].Source));
            });
        }

        [Theory]
        [InlineData(FoodBusinessOperatorType.Bottler, "pt", "engarrafado por")]
        [InlineData(FoodBusinessOperatorType.Packager, "hu", "csomagolta")]
        [InlineData(FoodBusinessOperatorType.Importer, "de", "eingeführt von")]
        [InlineData(FoodBusinessOperatorType.Vendor, "sv", "sålt av")]
        public void An_operator_takes_the_indication_of_its_paragraph(FoodBusinessOperatorType type, string language, string official)
        {
            Assert.Equal(official, Embedded.GetOfficial(OperatorTerms.GlossaryTerms(type).Single(), language));
        }

        [Theory]
        [InlineData("en", "produced", "bottled by")]
        [InlineData("cs", "vyrobeno", "plněno v")]
        [InlineData("fi", "tuottanut", "pullottanut")]
        [InlineData("sk", "vyrába", "do fliaš plní")]
        public void A_producer_who_bottles_shares_the_last_word_both_indications_end_with(string language, string first, string second)
        {
            string[] indications = [.. OperatorTerms.GlossaryTerms(FoodBusinessOperatorType.ProducerAndBottler).Select(term => Embedded.GetOfficial(term, language))];

            Assert.Equal([first, second], OperatorTerms.ShareLastWord(indications));
        }

        [Fact]
        public void One_indication_is_left_as_it_is()
        {
            Assert.Equal(["bottled by"], OperatorTerms.ShareLastWord(["bottled by"]));
        }

        private static Article46 ReadArticle()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-operators.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;

            return new Article46(
                root.GetProperty("terms").Deserialize<List<string>>()!,
                root.GetProperty("versions").Deserialize<Dictionary<string, string[]>>()!);
        }

        private sealed record Article46(List<string> Terms, Dictionary<string, string[]> Versions);
    }
}
