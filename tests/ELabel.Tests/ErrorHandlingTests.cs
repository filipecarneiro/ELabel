using AutoMapper;
using ELabel.Areas.Admin.Controllers;
using ELabel.Data;
using ELabel.Extensions;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;

namespace ELabel.Tests
{
    public class ErrorHandlingTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public void Bytes_that_are_not_an_image_have_no_size()
        {
            Assert.Null(ImageHelper.GetBiggerSideLenght("not an image"u8.ToArray()));
        }

        [Fact]
        public void Image_size_comes_from_its_bigger_side()
        {
            using SKBitmap bitmap = new(320, 600);
            using SKData png = bitmap.Encode(SKEncodedImageFormat.Png, 100);

            Assert.Equal(600, ImageHelper.GetBiggerSideLenght(png.ToArray()));
        }

        [Theory]
        [InlineData(null, "svg")]
        [InlineData("SVG", "svg")]
        [InlineData("png", "png")]
        [InlineData("JPG", "jpeg")]
        [InlineData("jpeg", "jpeg")]
        [InlineData("gif", null)]
        public void Qr_code_formats_are_normalised(string? format, string? expected)
        {
            Assert.Equal(expected, QrCodeController.NormalizeFormat(format));
        }

        [Fact]
        public void Qr_code_refuses_an_unknown_format()
        {
            IActionResult result = NewQrCodeController().Download("https://example.test/l/0849-25", format: "gif");

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public void Qr_code_refuses_content_too_long_to_encode()
        {
            IActionResult result = NewQrCodeController().Download(new string('x', 5000));

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public void Qr_code_svg_has_the_svg_media_type()
        {
            FileContentResult result = Assert.IsType<FileContentResult>(NewQrCodeController().Download("https://example.test/l/0849-25"));

            Assert.Equal("image/svg+xml", result.ContentType);
        }

        [Fact]
        public async Task Ingredient_created_in_the_admin_is_marked_custom()
        {
            using (ApplicationDbContext context = _database.CreateContext())
            {
                IngredientController controller = new(context, NewMapper(), NullLogger<IngredientController>.Instance);

                await controller.Create(new IngredientDto
                {
                    Id = Guid.Empty,
                    Name = "Chestnut tannin",
                    Category = IngredientCategory.Other,
                    Allergen = false,
                    Custom = false,
                    LocalizableStrings = new LocalizableStrings()
                });
            }

            using ApplicationDbContext check = _database.CreateContext();
            Assert.True((await check.Ingredient.SingleAsync(Token)).Custom);
        }

        private static QrCodeController NewQrCodeController() => new(NullLogger<QrCodeController>.Instance);

        private static IMapper NewMapper() => new MapperConfiguration(config => config.AddProfile<AutoMapperProfile>()).CreateMapper();

        public void Dispose() => _database.Dispose();
    }
}
