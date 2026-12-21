using ELabel.Localization;
using ELabel.Models;

namespace ELabel.Tests
{
    public class WineTypeMappingTests
    {
        [Theory]
        [InlineData(WineType.White, WineCategory.Wine, WineColour.White)]
        [InlineData(WineType.Red, WineCategory.Wine, WineColour.Red)]
        [InlineData(WineType.Rose, WineCategory.Wine, WineColour.Rose)]
        [InlineData(WineType.Orange, WineCategory.Wine, WineColour.Orange)]
        [InlineData(WineType.Sparkling, WineCategory.SparklingWine, null)]
        [InlineData(WineType.Fortified, WineCategory.LiqueurWine, null)]
        public void An_old_type_becomes_a_category_and_a_colour(WineType type, WineCategory category, WineColour? colour)
        {
            Assert.Equal(category, type.Category());
            Assert.Equal(colour, type.Colour());
        }

        [Fact]
        public void Every_colour_has_a_translation_in_every_language()
        {
            foreach (string path in Directory.GetFiles(Path.Combine(PipelineTests.RepositoryRoot(), "Resources"), "SharedResource*.resx"))
            {
                string resources = File.ReadAllText(path);
                Assert.All(Enum.GetValues<WineColour>(), colour => Assert.Contains($"<data name=\"{WineCategoryTerms.ResourceKey(colour)}\"", resources));
            }
        }
    }
}
