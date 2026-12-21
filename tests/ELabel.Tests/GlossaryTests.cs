using ELabel.Localization;
using System.Text;

namespace ELabel.Tests
{
    public class GlossaryTests
    {
        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private const string ValidTerm = """
            "Sweetener": {"source": "s", "languages": {"pt": {"official": "singular", "forms": {"singular": "Edulcorante", "plural": "Edulcorantes"}}}}
            """;

        public static TheoryData<string> Terms => new(Embedded.Terms.Keys);

        [Theory]
        [MemberData(nameof(Terms))]
        public void A_term_speaks_every_language_of_the_label(string term)
        {
            Assert.Equal(LabelLanguages().Order(), Embedded.Terms[term].Languages.Keys.Order());
        }

        [Fact]
        public void A_term_gives_its_official_wording_and_its_other_forms()
        {
            Assert.Equal("correttori di acidità", Embedded.FindOfficial("Acidity regulator", "it"));
            Assert.Equal("correttore di acidità", Embedded.Find("Acidity regulator", "it", GlossaryForm.Singular));
            Assert.Equal("regulador de acidez", Embedded.FindOfficial("Acidity regulator", "pt"));
        }

        [Fact]
        public void An_unknown_term_language_or_form_finds_nothing()
        {
            Assert.Null(Embedded.FindOfficial("Fairy dust", "pt"));
            Assert.Null(Embedded.FindOfficial("Acidity regulator", "xx"));
            Assert.Null(Embedded.Find("Acidity regulator", "pl", new GlossaryForm(GrammaticalNumber.Plural, "genitive")));
        }

        [Theory]
        [MemberData(nameof(Terms))]
        public void Every_language_offers_the_same_numbers_of_a_term(string term)
        {
            // Cases are a language's own: a language without them declines nothing.
            IReadOnlyDictionary<string, GlossaryEntry> languages = Embedded.Terms[term].Languages;
            GrammaticalNumber[] english = [.. languages["en"].Forms.Keys.Select(form => form.Number).Distinct().Order()];

            Assert.All(languages, language => Assert.Equal(english, language.Value.Forms.Keys.Select(form => form.Number).Distinct().Order()));
        }

        [Fact]
        public void Forms_awaiting_native_review_are_reported_per_language()
        {
            StringBuilder report = new();
            foreach (IGrouping<string, string> language in UnverifiedForms().GroupBy(form => form.Language, form => form.Text).OrderBy(group => group.Key))
                report.AppendLine($"{language.Key}: {language.Count()} unverified: {string.Join("; ", language)}");

            TestContext.Current.TestOutputHelper?.WriteLine(report.ToString());
            Assert.NotEqual(0, report.Length);
        }

        [Theory]
        [InlineData("singular", GrammaticalNumber.Singular, GlossaryForm.Nominative)]
        [InlineData("plural", GrammaticalNumber.Plural, GlossaryForm.Nominative)]
        [InlineData("genitive.plural", GrammaticalNumber.Plural, "genitive")]
        [InlineData("invariable", GrammaticalNumber.Invariable, GlossaryForm.Nominative)]
        public void A_form_key_names_number_and_case(string key, GrammaticalNumber number, string grammaticalCase)
        {
            GlossaryForm form = GlossaryForm.Parse(key);

            Assert.Equal(new GlossaryForm(number, grammaticalCase), form);
            Assert.Equal(key, form.Key);
        }

        [Theory]
        [InlineData("dual")]
        [InlineData("Plural")]
        [InlineData("nominative.plural.extra")]
        [InlineData(".plural")]
        public void A_malformed_form_key_is_refused(string key)
        {
            Assert.Throws<FormatException>(() => GlossaryForm.Parse(key));
        }

        [Fact]
        public void A_term_the_label_always_shows_fails_loudly_when_missing()
        {
            KeyNotFoundException missing = Assert.Throws<KeyNotFoundException>(() => Embedded.GetOfficial("salt", "xx"));

            Assert.Contains("'salt' in 'xx'", missing.Message);
        }

        [Fact]
        public void A_well_formed_file_loads()
        {
            Glossary glossary = Load(ValidTerm);

            Assert.Equal("Edulcorantes", glossary.Find("Sweetener", "pt", GlossaryForm.Plural));
        }

        [Theory]
        [InlineData("""
            "Sweetener": {"source": "s", "languages": {"pt": {"official": "plural", "forms": {"singular": "Edulcorante"}}}}
            """, "official form 'plural' is missing")]
        [InlineData("""
            "Sweetener": {"source": "unknown", "languages": {}}
            """, "unknown source")]
        [InlineData("""
            "Sweetener": {"source": "s", "languages": {"pt": {"official": "singular", "forms": {"singular": " "}}}}
            """, "blank")]
        [InlineData("""
            "Sweetener": {"source": "s", "languages": {"pt": {"official": "singular", "forms": {"singular": "Edulcorante"}, "gender": "Masculine"}}}
            """, "not a gender")]
        [InlineData("""
            "Sweetener": {"source": "s", "languages": {"pt": {"official": "singular", "forms": {"dual": "Edulcorante"}}}}
            """, "not a glossary form")]
        [InlineData("""
            "Sweetener": {"source": "s", "languages": {"pt": {"official": "singular", "forms": {"singular": "Edulcorante"}, "verified": true}}}
            """, "verified")]
        [InlineData("""
            "Salt": {"source": "s", "languages": {"pt": {"official": "invariable", "forms": {"invariable": "sal", "plural": "sais"}}}}
            """, "invariable term has no other number")]
        [InlineData("""
            "Salt": {"source": "s", "languages": {"pt": {"official": "invariable", "forms": {"invariable": "sal"}, "note": ""}}}
            """, "note is blank")]
        public void A_malformed_file_is_refused_with_the_reason(string term, string reason)
        {
            InvalidDataException refused = Assert.Throws<InvalidDataException>(() => Load(term));

            Assert.Contains(reason, refused.Message);
        }

        [Fact]
        public void An_invariable_term_may_decline_in_case()
        {
            Glossary glossary = Load("""
                "salt": {"source": "s", "languages": {"pl": {"official": "invariable", "forms": {"invariable": "sól", "genitive.invariable": "soli"}}}}
                """);

            Assert.Equal("soli", glossary.Find("salt", "pl", new GlossaryForm(GrammaticalNumber.Invariable, "genitive")));
        }

        private static Glossary Load(string term)
        {
            string json = $$$"""{"about": "", "read": "", "sources": {"s": "Source"}, "terms": { {{{term}}} }}""";

            return Glossary.Load(new MemoryStream(Encoding.UTF8.GetBytes(json)));
        }

        private static IEnumerable<(string Term, string Language, string Text)> UnverifiedForms() =>
            (from term in Embedded.Terms
             from language in term.Value.Languages
             from form in language.Value.UnverifiedForms
             select (term.Key, language.Key, language.Value.Forms[form]))
            .Concat(
                from term in Embedded.Terms
                from language in term.Value.Languages
                where language.Value.Note is not null
                select (term.Key, language.Key, $"{language.Value.OfficialText} ({language.Value.Note})"));

        private static IEnumerable<string> LabelLanguages() =>
            Directory.GetFiles(Path.Combine(PipelineTests.RepositoryRoot(), "Resources"), "SharedResource.*.resx")
                .Select(path => Path.GetFileNameWithoutExtension(path).Split('.')[1])
                .Append("en");
    }
}
