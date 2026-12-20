using ELabel.Localization;
using System.Globalization;

namespace ELabel.Tests
{
    public class TextCaseTests
    {
        [Theory]
        [InlineData("ingredientes e declaração nutricional", "pt", "Ingredientes e declaração nutricional")]
        [InlineData("συστατικά", "el", "Συστατικά")]
        [InlineData("Zutaten", "de", "Zutaten")]
        [InlineData("", "en", "")]
        public void Only_the_first_letter_is_raised(string text, string language, string expected) =>
            Assert.Equal(expected, TextCase.UpperFirst(text, CultureInfo.GetCultureInfo(language)));
    }
}
