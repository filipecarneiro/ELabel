using ELabel.Localization;
using System.Text.Json;

namespace ELabel.Tests
{
    public class CountryNamesTests
    {
        private static readonly string[] Languages = "bg es cs da de et el en fr ga hr it lv lt hu mt nl pl pt ro sk sl fi sv".Split(' ');

        [Fact]
        public void Every_code_has_a_name_in_every_official_language()
        {
            CountryNames names = CountryNames.LoadEmbedded();

            Assert.Equal(253, names.Names.Count);
            Assert.All(names.Names, country =>
            {
                Assert.Matches("^[A-Z]{2}$", country.Key);
                Assert.Equal(Languages.Order(), country.Value.Keys.Order());
                Assert.All(country.Value.Values, name => Assert.False(string.IsNullOrWhiteSpace(name)));
            });
        }

        [Theory]
        [InlineData("bg")]
        [InlineData("el")]
        public void A_name_in_a_non_latin_alphabet_has_no_latin_look_alike(string language)
        {
            Assert.All(CountryNames.LoadEmbedded().Names, country =>
                Assert.DoesNotMatch(@"\p{IsBasicLatin}", new string(country.Value[language].Where(char.IsLetter).ToArray())));
        }

        [Theory]
        [InlineData("PT", "pt", "Portugal")]
        [InlineData("DE", "pl", "Niemcy")]
        [InlineData("EU", "fr", "Union européenne")]
        [InlineData("IE", "ga", "Éire")]
        public void A_known_code_is_named_in_the_language(string code, string language, string name) =>
            Assert.Equal(name, CountryNames.LoadEmbedded().Find(code, language));

        [Theory]
        [InlineData("XK", "en")]
        [InlineData("PT", "lb")]
        public void An_unknown_code_or_language_has_no_name(string code, string language) =>
            Assert.Null(CountryNames.LoadEmbedded().Find(code, language));

        [Fact]
        public void Every_language_introduces_the_country_with_the_title_of_article_45()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-provenance.json");
            Dictionary<string, string> versions = JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("versions").Deserialize<Dictionary<string, string>>()!;
            GlossaryTerm entry = Glossary.LoadEmbedded().Terms["indication of provenance"];

            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages.Where(language => language.Key != "ga"), language => Assert.Equal(versions[language.Key], language.Value.OfficialText));
            Assert.Equal(versions["en"], entry.Languages["ga"].OfficialText);
            Assert.NotNull(entry.Languages["ga"].Note);
        }
    }
}
