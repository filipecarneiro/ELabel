using ELabel.Localization;
using ELabel.Models;
using System.Text.Json;

namespace ELabel.Tests
{
    public class NutritionPortionTests
    {
        [Fact]
        public void Scaling_a_portion_to_100_ml_scales_every_value()
        {
            NutritionInformation portion = new() { PortionVolume = 150f, Energy = new Energy(120f, 501f), FatTotal = 0.3f, FatSaturates = 0.15f, CarbohydrateTotal = 3f, CarbohydrateSugar = 1.5f, Protein = 0.6f, Salt = 0.03f };

            NutritionInformation per100 = portion.ScaledTo(100f);

            Assert.Equal(100f, per100.PortionVolume);
            Assert.Equal(80f, per100.Energy.Kilocalorie, 3);
            Assert.Equal(334f, per100.Energy.Kilojoule!.Value, 3);
            Assert.Equal(0.2f, per100.FatTotal, 3);
            Assert.Equal(0.1f, per100.FatSaturates, 3);
            Assert.Equal(2f, per100.CarbohydrateTotal, 3);
            Assert.Equal(1f, per100.CarbohydrateSugar, 3);
            Assert.Equal(0.4f, per100.Protein, 3);
            Assert.Equal(0.02f, per100.Salt, 3);
        }

        [Fact]
        public void Scaling_keeps_a_kilojoule_value_left_to_be_calculated()
        {
            NutritionInformation portion = new() { PortionVolume = 150f, Energy = new Energy(120f) };

            Assert.Null(portion.ScaledTo(100f).Energy.Kilojoule);
        }

        [Fact]
        public void The_portion_is_named_from_the_title_of_article_33_and_a_rebuilt_one_carries_a_note()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-nutrition-portion.json");
            JsonElement fixture = JsonDocument.Parse(File.ReadAllText(path)).RootElement;
            Dictionary<string, string> titles = fixture.GetProperty("title").Deserialize<Dictionary<string, string>>()!;
            Dictionary<string, string> phrases = fixture.GetProperty("phrase").Deserialize<Dictionary<string, string>>()!;
            GlossaryTerm entry = Glossary.LoadEmbedded().Terms["per portion"];

            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
            {
                Assert.Equal(phrases[language.Key], language.Value.OfficialText);
                Assert.Equal(!titles[language.Key].Contains(phrases[language.Key], StringComparison.Ordinal), language.Value.Note is not null);
            });
        }
    }
}
