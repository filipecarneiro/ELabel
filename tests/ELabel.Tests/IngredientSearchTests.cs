using ELabel.Areas.Admin.Controllers;

namespace ELabel.Tests
{
    public class IngredientSearchTests
    {
        [Theory]
        [InlineData("300", (ushort)300)]
        [InlineData("e300", (ushort)300)]
        [InlineData("E300", (ushort)300)]
        [InlineData("e 300", (ushort)300)]
        [InlineData("sulphites", null)]
        [InlineData("e", null)]
        [InlineData("-300", null)]
        [InlineData("70000", null)]
        public void E_numbers_are_read_with_or_without_the_prefix(string filterText, ushort? expected)
        {
            Assert.Equal(expected, IngredientController.ParseENumber(filterText));
        }
    }
}
