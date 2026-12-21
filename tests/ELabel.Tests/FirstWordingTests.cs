namespace ELabel.Tests
{
    public class FirstWordingTests
    {
        [Theory]
        [InlineData("wartość energetyczna (energia)", "wartość energetyczna")]
        [InlineData("komplexotvorná látka (sekvestrant)", "komplexotvorná látka")]
        [InlineData("kwas L-(+)-winowy", "kwas L-(+)-winowy")]
        [InlineData("energia", "energia")]
        public void Only_a_trailing_alternative_in_parentheses_is_dropped(string law, string label)
        {
            Assert.Equal(label, FirstWording.Of(law));
        }
    }
}
