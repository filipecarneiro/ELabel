using ELabel.Models;

namespace ELabel.Tests
{
    public class EnergyConversionTests
    {
        // Annex XIV of Regulation (EU) No 1169/2011: "alcohol (ethanol) 29 kJ/g – 7 kcal/g",
        // "carbohydrate (except polyols) 17 kJ/g – 4 kcal/g", "organic acid 13 kJ/g – 3 kcal/g".
        [Theory]
        [InlineData(EnergyConversion.KilocaloriesPerGramOfAlcohol, 7f)]
        [InlineData(EnergyConversion.KilocaloriesPerGramOfCarbohydrate, 4f)]
        [InlineData(EnergyConversion.KilocaloriesPerGramOfOrganicAcid, 3f)]
        [InlineData(EnergyConversion.KilojoulesPerGramOfAlcohol, 29f)]
        [InlineData(EnergyConversion.KilojoulesPerGramOfCarbohydrate, 17f)]
        [InlineData(EnergyConversion.KilojoulesPerGramOfOrganicAcid, 13f)]
        public void Each_factor_is_the_one_annex_xiv_gives(float factor, float annexXiv)
        {
            Assert.Equal(annexXiv, factor);
        }

        [Fact]
        public void A_wine_of_12_percent_with_its_sugar_and_acidity_gives_the_energy_of_annex_xiv()
        {
            // 100 ml of a wine at 12 % vol., 2 g/l of sugar and 6 g/l of acidity.
            float litres = 0.1f;
            float kilocalories = litres * (
                (EnergyConversion.GramsOfAlcoholPerLitrePerPercent * 12 * EnergyConversion.KilocaloriesPerGramOfAlcohol)
                + (2 * EnergyConversion.KilocaloriesPerGramOfCarbohydrate)
                + (6 * EnergyConversion.KilocaloriesPerGramOfOrganicAcid));

            Assert.Equal(68.96f, kilocalories, 0.001f);
        }

        [Fact]
        public void The_same_wine_in_kilojoules_takes_the_kilojoule_factors_not_4_184_times_its_kilocalories()
        {
            float litres = 0.1f;
            float kilojoules = litres * (
                (EnergyConversion.GramsOfAlcoholPerLitrePerPercent * 12 * EnergyConversion.KilojoulesPerGramOfAlcohol)
                + (2 * EnergyConversion.KilojoulesPerGramOfCarbohydrate)
                + (6 * EnergyConversion.KilojoulesPerGramOfOrganicAcid));

            Assert.Equal(286.12f, kilojoules, 0.001f);
            Assert.NotEqual(MathF.Round(68.96f * EnergyConversion.KilojoulesPerKilocalorie, 1), MathF.Round(kilojoules, 1));
        }

        [Fact]
        public void Kilojoules_without_a_value_follow_the_kilocalories()
        {
            Assert.Equal(305.4f, new Energy(73f).KilojouleValue);
        }
    }
}
