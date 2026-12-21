using ELabel.Localization;

namespace ELabel.Tests
{
    public class ProvenancePhrasesTests
    {
        private static readonly string[] Languages = "bg es cs da de et el en fr ga hr it lv lt hu mt nl pl pt ro sk sl fi sv".Split(' ');

        private static readonly ProvenancePhrases Phrases = ProvenancePhrases.LoadEmbedded();

        [Fact]
        public void Every_main_wine_country_has_a_phrase_in_every_official_language()
        {
            Assert.Equal("AT BG DE ES FR GR HR HU IT PT RO SI".Split(' '), Phrases.Phrases.Keys.Order());
            Assert.All(Phrases.Phrases.Values, row =>
            {
                Assert.Equal(Languages.Order(), row.Keys.Order());
                Assert.All(row.Values, phrase => Assert.False(string.IsNullOrWhiteSpace(phrase)));
            });
        }

        [Fact]
        public void Every_phrase_keeps_the_noun_of_the_product_of_term()
        {
            Assert.Equal(23, Phrases.Terms.Count);
            Assert.All(Phrases.Phrases.Values, row => Assert.All(row.Where(phrase => phrase.Key != "ga"), phrase =>
            {
                string[] words = Phrases.Terms[phrase.Key].Split(' ');
                bool countryFirst = words[0].Contains('…') || words[0].Contains("..");
                if (countryFirst)
                    Assert.EndsWith(" " + words[^1], phrase.Value);
                else
                    Assert.StartsWith(words[0] + " ", phrase.Value);
            }));
        }

        [Theory]
        [InlineData("bg")]
        [InlineData("da")]
        [InlineData("de")]
        [InlineData("en")]
        [InlineData("es")]
        [InlineData("nl")]
        [InlineData("sv")]
        public void A_language_without_cases_names_the_country_as_the_authority_table_does(string language)
        {
            CountryNames names = CountryNames.LoadEmbedded();

            Assert.All(Phrases.Phrases, row => Assert.EndsWith(" " + names.Find(row.Key, language), row.Value[language]));
        }

        [Fact]
        public void Irish_takes_the_english_phrase() =>
            Assert.All(Phrases.Phrases.Values, row => Assert.Equal(row["en"], row["ga"]));

        [Theory]
        [InlineData("PT", "pt", "produto de Portugal")]
        [InlineData("DE", "pt", "produto da Alemanha")]
        [InlineData("PT", "pl", "produkt Portugalii")]
        [InlineData("IT", "fr", "produit d'Italie")]
        [InlineData("GR", "el", "προϊόν της Ελλάδας")]
        [InlineData("HU", "fi", "unkarilainen tuote")]
        [InlineData("SI", "hu", "szlovéniai termék")]
        [InlineData("PT", "it", "prodotto del Portogallo")]
        public void A_phrase_inflects_the_country_as_the_language_requires(string country, string language, string phrase) =>
            Assert.Equal(phrase, Phrases.Find(country, language));

        [Theory]
        [InlineData("PT", "pt", "produto de Portugal")]
        [InlineData("ZA", "en", "Indication of provenance: South Africa")]
        [InlineData("US", "fr", "Indication de la provenance : États-Unis")]
        [InlineData("XK", "en", "Indication of provenance: XK")]
        public void A_country_without_a_phrase_falls_back_to_the_title_of_article_45(string country, string language, string line) =>
            Assert.Equal(line, ProvenancePhrases.Line(Phrases, Glossary.LoadEmbedded(), CountryNames.LoadEmbedded(), country, language));
    }
}
