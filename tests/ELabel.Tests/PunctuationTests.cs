using ELabel.Localization;

namespace ELabel.Tests
{
    public class PunctuationTests
    {
        [Theory]
        [InlineData("fr", "\u00A0: ")]
        [InlineData("en", ": ")]
        [InlineData("pt", ": ")]
        public void French_sets_a_no_break_space_before_a_colon(string language, string colon)
        {
            Assert.Equal(colon, Punctuation.Colon(language));
        }
    }
}
