using ELabel.Models;
using ELabel.ViewModels;
using System.ComponentModel.DataAnnotations;

namespace ELabel.Tests
{
    public class ProductVolumeTests
    {
        [Theory]
        [InlineData(0.01f)]
        [InlineData(0.75f)]
        [InlineData(1.5f)]
        [InlineData(60f)]
        public void Volumes_from_a_miniature_to_a_keg_are_accepted(float? volume)
        {
            Assert.Empty(Validate(volume));
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(-0.75f)]
        [InlineData(750f)]
        public void Volumes_outside_the_range_are_refused_with_a_readable_message(float? volume)
        {
            ValidationResult error = Assert.Single(Validate(volume));

            Assert.Equal(Product.VolumeRangeMessage, error.ErrorMessage);
        }

        [Fact]
        public void A_missing_volume_is_refused_as_a_compulsory_particular()
        {
            Assert.Equal(Product.VolumeRequiredMessage, Assert.Single(Validate(null)).ErrorMessage);
        }

        private static List<ValidationResult> Validate(float? volume)
        {
            WineProductCreateDto dto = new() { Name = "Reserva", WineInformation = new(), Volume = volume };
            List<ValidationResult> results = [];
            Validator.TryValidateProperty(volume, new ValidationContext(dto) { MemberName = nameof(WineProductCreateDto.Volume) }, results);

            return results;
        }
    }
}
