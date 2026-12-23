using ELabel.Localization;
using ELabel.Models;
using ELabel.TagHelpers;
using ELabel.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace ELabel.Tests
{
    public class CountryCodeTests
    {
        [Theory]
        [InlineData("Portugal")]
        [InlineData("pt")]
        [InlineData("P")]
        [InlineData("XX")]
        public void A_country_the_list_lacks_gets_one_message_that_says_what_to_choose(string country)
        {
            Logistics logistics = new() { Country = country };
            List<ValidationResult> results = [];

            Validator.TryValidateObject(logistics, new ValidationContext(logistics), results, validateAllProperties: true);

            Assert.NotEmpty(results);
            Assert.All(results, result => Assert.Equal(Logistics.CountryCodeMessage, result.ErrorMessage));
        }

        [Theory]
        [InlineData("PT")]
        [InlineData("US")]
        [InlineData(null)]
        public void Any_country_of_the_list_is_a_country_of_origin(string? country)
        {
            Logistics logistics = new() { Country = country };

            Assert.True(Validator.TryValidateObject(logistics, new ValidationContext(logistics), [], validateAllProperties: true));
        }

        [Theory]
        [InlineData("ES", true)]
        [InlineData("GR", true)]
        [InlineData("US", false)]
        [InlineData("CH", false)]
        public void Only_a_Member_State_is_a_Member_State_of_bottling(string country, bool valid)
        {
            FoodBusinessOperator bottler = new() { Type = FoodBusinessOperatorType.Bottler, Address = "Baião", BottlingPlace = "Valença", BottlingCountry = country };

            Assert.Equal(valid, Validator.TryValidateObject(bottler, new ValidationContext(bottler), [], validateAllProperties: true));
        }

        [Fact]
        public void The_27_Member_States_have_an_English_name_in_the_country_table()
        {
            Assert.Equal(27, MemberStates.Codes.Count);
            Assert.All(MemberStates.Codes, code => Assert.NotNull(CountryCodeAttribute.Names.Find(code, "en")));
        }

        [Fact]
        public void The_list_of_origins_puts_the_Member_States_first_by_English_name_with_their_code()
        {
            List<SelectListItem> items = FormFieldTagHelper.CountryItems(new CountryCodeAttribute(), current: null).ToList();

            Assert.Equal(("Austria (AT)", "AT", "Member States"), (items[0].Text, items[0].Value, items[0].Group!.Name));
            Assert.Equal(27, items.Count(item => item.Group!.Name == "Member States"));
            Assert.Equal("Other countries", items[27].Group!.Name);
            Assert.Contains(items, item => item.Text == "Portugal (PT)");
        }

        [Fact]
        public void A_stored_code_the_list_lacks_stays_as_an_option_so_saving_reports_it()
        {
            List<SelectListItem> items = FormFieldTagHelper.CountryItems(new CountryCodeAttribute { MemberStateOnly = true }, current: "US").ToList();

            Assert.Equal(("US (not in the list)", "US"), (items[0].Text, items[0].Value));
            Assert.Equal(28, items.Count);
            Assert.All(items, item => Assert.Null(item.Group));
        }
    }
}
