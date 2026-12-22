using ELabel.TagHelpers;
using System.ComponentModel.DataAnnotations;

namespace ELabel.Tests
{
    public class FormFieldInputTypeTests
    {
        [Theory]
        [InlineData(typeof(ushort))]
        [InlineData(typeof(short))]
        [InlineData(typeof(int))]
        [InlineData(typeof(uint))]
        [InlineData(typeof(long))]
        public void Whole_numbers_get_a_number_input(Type type)
        {
            Assert.Equal("number", FormFieldTagHelper.InputType(type, dataTypeName: null));
        }

        [Fact]
        public void An_ean_stays_a_text_input_so_its_digits_are_kept()
        {
            Assert.Equal("text", FormFieldTagHelper.InputType(typeof(ulong), dataTypeName: null));
        }

        [Fact]
        public void A_decimal_stays_a_text_input_that_takes_the_culture_separator()
        {
            Assert.Equal("text", FormFieldTagHelper.InputType(typeof(float), dataTypeName: null));
        }

        [Fact]
        public void A_url_gets_a_url_input()
        {
            Assert.Equal("url", FormFieldTagHelper.InputType(typeof(string), nameof(DataType.Url)));
        }
    }
}
