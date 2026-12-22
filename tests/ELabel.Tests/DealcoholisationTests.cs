using ELabel.Localization;
using ELabel.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace ELabel.Tests
{
    public class DealcoholisationTests
    {
        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly JsonElement Terms = ReadData("official-dealcoholisation.json");

        private static readonly JsonElement Minima = ReadData("official-category-minima.json");

        public static TheoryData<int> TermIndexes => new(0, 1);

        public static TheoryData<int> MinimumIndexes => new(Enumerable.Range(0, Minima.GetProperty("minima").GetArrayLength()));

        [Theory]
        [MemberData(nameof(TermIndexes))]
        public void Every_language_words_the_term_as_article_119_1_a_does(int index)
        {
            string term = Terms.GetProperty("terms")[index].GetString()!;
            Dictionary<string, string[]> wording = Terms.GetProperty("wording").Deserialize<Dictionary<string, string[]>>()!;
            GlossaryTerm entry = Embedded.Terms[term];

            Assert.Equal("reg-1308-2013-art-119-1-a", entry.Source);
            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language => Assert.Equal(wording[language.Key][index], language.Value.OfficialText));
        }

        [Theory]
        [InlineData(Dealcoholisation.None, null)]
        [InlineData(Dealcoholisation.Dealcoholised, "de-alcoholised")]
        [InlineData(Dealcoholisation.PartiallyDealcoholised, "partially de-alcoholised")]
        public void A_de_alcoholised_wine_takes_its_term(Dealcoholisation dealcoholisation, string? term)
        {
            Assert.Equal(term, WineCategoryTerms.GlossaryTerm(dealcoholisation));
        }

        [Theory]
        [MemberData(nameof(MinimumIndexes))]
        public void The_minimum_of_a_category_is_the_one_annex_vii_sets(int index)
        {
            JsonElement row = Minima.GetProperty("minima")[index];
            WineCategory category = Enum.Parse<WineCategory>(row.GetProperty("category").GetString()!);
            WineGrowingZone? zone = row.GetProperty("zone").GetString() is string name ? Enum.Parse<WineGrowingZone>(name) : null;
            bool protectedIndication = row.GetProperty("protectedIndication").GetBoolean();
            float minimum = row.GetProperty("minimum").GetSingle();

            Assert.Equal(minimum, CategoryMinimumAlcohol.For(category, zone, protectedIndication));
            if (row.TryGetProperty("via", out JsonElement via))
                Assert.Equal(minimum, CategoryMinimumAlcohol.For(Enum.Parse<WineCategory>(via.GetString()!), zone, protectedIndication: false));
            else
                Assert.Contains($"{minimum.ToString(System.Globalization.CultureInfo.GetCultureInfo("pt"))} % volume", row.GetProperty("text").GetString());
        }

        [Fact]
        public void Only_wine_and_points_4_to_9_may_be_de_alcoholised()
        {
            WineCategory[] allowed = [.. Enum.GetValues<WineCategory>().Where(CategoryMinimumAlcohol.AllowsDealcoholisation)];

            Assert.Equal([WineCategory.Wine, WineCategory.SparklingWine, WineCategory.QualitySparklingWine, WineCategory.QualityAromaticSparklingWine,
                WineCategory.AeratedSparklingWine, WineCategory.SemiSparklingWine, WineCategory.AeratedSemiSparklingWine], allowed);
            Assert.All(allowed, category => Assert.NotNull(CategoryMinimumAlcohol.For(category, WineGrowingZone.C, false)));
        }

        [Theory]
        [InlineData(WineCategory.Wine, Dealcoholisation.Dealcoholised, 0.5f, null, false, null)]
        [InlineData(WineCategory.Wine, Dealcoholisation.Dealcoholised, 0.6f, null, false, "Alcohol")]
        [InlineData(WineCategory.Wine, Dealcoholisation.PartiallyDealcoholised, 8.4f, WineGrowingZone.AOrB, false, null)]
        [InlineData(WineCategory.Wine, Dealcoholisation.PartiallyDealcoholised, 8.5f, WineGrowingZone.AOrB, false, "Alcohol")]
        [InlineData(WineCategory.Wine, Dealcoholisation.PartiallyDealcoholised, 8.5f, WineGrowingZone.C, false, null)]
        [InlineData(WineCategory.Wine, Dealcoholisation.PartiallyDealcoholised, 4.5f, WineGrowingZone.C, true, "Alcohol")]
        [InlineData(WineCategory.Wine, Dealcoholisation.PartiallyDealcoholised, 0.5f, WineGrowingZone.C, false, "Alcohol")]
        [InlineData(WineCategory.Wine, Dealcoholisation.PartiallyDealcoholised, 5f, null, false, "GrowingZone")]
        [InlineData(WineCategory.SparklingWine, Dealcoholisation.PartiallyDealcoholised, 7f, null, false, null)]
        [InlineData(WineCategory.SemiSparklingWine, Dealcoholisation.PartiallyDealcoholised, 7f, null, false, "Alcohol")]
        [InlineData(WineCategory.LiqueurWine, Dealcoholisation.Dealcoholised, 0f, null, false, "Dealcoholisation")]
        [InlineData(WineCategory.GrapeMust, Dealcoholisation.Dealcoholised, 0f, null, false, "Dealcoholisation")]
        [InlineData(WineCategory.LiqueurWine, Dealcoholisation.None, 18f, null, false, null)]
        public void A_de_alcoholised_wine_is_checked_against_the_band_of_its_term(WineCategory category, Dealcoholisation dealcoholisation, float alcohol, WineGrowingZone? zone, bool protectedIndication, string? invalidMember)
        {
            WineInformation wine = new() { Category = category, SugarContent = WineSugarContent.Brut, Dealcoholisation = dealcoholisation, Alcohol = alcohol, GrowingZone = zone, ProtectedIndication = protectedIndication };
            List<ValidationResult> results = [];

            bool valid = Validator.TryValidateObject(wine, new ValidationContext(wine), results, validateAllProperties: true);

            Assert.Equal(invalidMember is null, valid);
            if (invalidMember is not null)
                Assert.Contains(results, result => result.MemberNames.Contains(invalidMember));
        }

        [Theory]
        [InlineData(null, 0f)]
        [InlineData(WineCategory.Wine, null)]
        public void A_de_alcoholised_wine_without_a_category_or_an_alcohol_is_refused(WineCategory? category, float? alcohol)
        {
            WineInformation wine = new() { Category = category, Dealcoholisation = Dealcoholisation.Dealcoholised, Alcohol = alcohol };

            Assert.False(Validator.TryValidateObject(wine, new ValidationContext(wine), [], validateAllProperties: true));
        }

        private static JsonElement ReadData(string file)
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", file);
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.Clone();
        }
    }
}
