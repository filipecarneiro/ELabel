using ELabel.Localization;
using System.Text.Json;

namespace ELabel.Tests
{
    public class AllergenTermsTests
    {
        // The Annex I Part A column each glossary term is picked from.
        private static readonly Dictionary<string, string> ColumnOfTerm = new()
        {
            ["sulphites"] = "sulphites",
            ["sulphur dioxide"] = "sulphites",
            ["egg"] = "eggs",
            ["egg protein"] = "eggs",
            ["egg product"] = "eggs",
            ["egg lysozyme"] = "eggs",
            ["egg albumin"] = "eggs",
            ["milk"] = "milk",
            ["milk products"] = "milk",
            ["milk casein"] = "milk",
            ["milk protein"] = "milk",
        };

        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly Dictionary<string, Dictionary<string, string[]>> Rows = ReadRows();

        public static TheoryData<string> Terms => new(ColumnOfTerm.Keys);

        [Theory]
        [MemberData(nameof(Terms))]
        public void Every_language_shows_a_term_of_its_own_annex_i_row(string term)
        {
            Assert.All(Embedded.Terms[term].Languages.Where(language => language.Value.Note is null), language =>
            {
                string[] row = Rows[language.Key][ColumnOfTerm[term]];
                Assert.True(row.Contains(language.Value.OfficialText), $"{language.Key} '{term}': '{language.Value.OfficialText}' is not in its row");
            });
        }

        [Fact]
        public void Each_language_gives_every_alternative_of_a_column_a_distinct_term()
        {
            foreach (IGrouping<string, string> column in ColumnOfTerm.GroupBy(pair => pair.Value, pair => pair.Key))
                foreach (string language in Rows.Keys)
                    Assert.Equal(column.Count(), column.Select(term => Embedded.FindOfficial(term, language)).Distinct().Count());
        }

        [Theory]
        [InlineData("Sulphites", "pt", "sulfitos")]
        [InlineData("Milk casein", "de", "Kasein aus Milch")]
        [InlineData(" milk protein ", "sk", "mliečna bielkovina")]
        [InlineData("Egg", "fi", "kananmunaa")]
        [InlineData("Sulphites", "fi", "sulfiitteja")]
        public void An_ingredient_named_as_the_annex_takes_its_official_name(string ingredientName, string language, string official)
        {
            Assert.Equal(official, Embedded.FindIngredientName(ingredientName, language));
        }

        [Theory]
        [InlineData("Dry")]
        [InlineData("Salt")]
        [InlineData("Honey")]
        public void An_ingredient_the_annexes_of_ingredients_do_not_name_keeps_its_own_translation(string ingredientName)
        {
            Assert.Null(Embedded.FindIngredientName(ingredientName, "pt"));
        }

        private static Dictionary<string, Dictionary<string, string[]>> ReadRows()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-allergen-terms.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

            return document.RootElement.GetProperty("terms").Deserialize<Dictionary<string, Dictionary<string, string[]>>>()!;
        }
    }
}
