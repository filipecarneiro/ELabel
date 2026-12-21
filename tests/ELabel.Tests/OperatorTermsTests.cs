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
        public void Every_operator_type_but_none_names_an_indication_of_article_46()
        {
            Assert.Null(OperatorTerms.GlossaryTerm(FoodBusinessOperatorType.None));
            Assert.All(Enum.GetValues<FoodBusinessOperatorType>().Where(type => type != FoodBusinessOperatorType.None), type =>
                Assert.StartsWith(Source, Embedded.Terms[OperatorTerms.GlossaryTerm(type)!].Source));
        }

        [Theory]
        [InlineData(FoodBusinessOperatorType.Bottler, "pt", "engarrafado por")]
        [InlineData(FoodBusinessOperatorType.Packager, "hu", "csomagolta")]
        [InlineData(FoodBusinessOperatorType.Importer, "de", "eingeführt von")]
        [InlineData(FoodBusinessOperatorType.Vendor, "sv", "sålt av")]
        public void An_operator_takes_the_indication_of_its_paragraph(FoodBusinessOperatorType type, string language, string official)
        {
            Assert.Equal(official, Embedded.GetOfficial(OperatorTerms.GlossaryTerm(type)!, language));
        }

        [Theory]
        [InlineData("en", "produced and bottled by")]
        [InlineData("pt", "produzido e engarrafado por")]
        [InlineData("cs", "vyrobeno a plněno v")]
        [InlineData("fi", "tuottanut ja pullottanut")]
        [InlineData("sk", "vyrába a do fliaš plní")]
        public void A_producer_who_bottles_joins_both_indications_writing_a_shared_last_word_once(string language, string grouped)
        {
            Assert.Equal(grouped, Embedded.GetOfficial(OperatorTerms.GlossaryTerm(FoodBusinessOperatorType.ProducerAndBottler)!, language));
        }

        [Theory]
        [InlineData("el", "παράγεται και εμφιαλώνεται από")]
        [InlineData("hr", "proizvodi i puni")]
        public void Indications_that_differ_in_grammar_are_reworded_as_a_group_awaiting_review(string language, string grouped)
        {
            GlossaryEntry entry = Embedded.Terms["produced and bottled by"].Languages[language];

            Assert.Equal(grouped, entry.OfficialText);
            Assert.NotNull(entry.Note);
        }

        [Fact]
        public void Only_greek_croatian_and_irish_depart_from_joining_both_indications()
        {
            Assert.Equal(["el", "ga", "hr"], Embedded.Terms["produced and bottled by"].Languages.Where(language => language.Value.Note is not null).Select(language => language.Key).Order());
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
