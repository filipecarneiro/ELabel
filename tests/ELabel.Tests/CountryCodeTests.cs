using ELabel.Models;
using System.ComponentModel.DataAnnotations;

namespace ELabel.Tests
{
    public class CountryCodeTests
    {
        [Theory]
        [InlineData("Portugal")]
        [InlineData("pt")]
        [InlineData("P")]
        public void A_country_that_is_not_a_two_letter_code_gets_one_message_that_says_what_to_type(string country)
        {
            Logistics logistics = new() { Country = country };
            List<ValidationResult> results = [];

            Validator.TryValidateObject(logistics, new ValidationContext(logistics), results, validateAllProperties: true);

            Assert.NotEmpty(results);
            Assert.All(results, result => Assert.Equal(Logistics.CountryCodeMessage, result.ErrorMessage));
        }

        [Fact]
        public void A_two_letter_code_is_accepted()
        {
            Logistics logistics = new() { Country = "PT" };

            Assert.True(Validator.TryValidateObject(logistics, new ValidationContext(logistics), [], validateAllProperties: true));
        }
    }
}
