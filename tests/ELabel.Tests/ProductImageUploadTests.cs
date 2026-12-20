using ELabel.Areas.Admin.Controllers;
using ELabel.Data;
using ELabel.Extensions;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ELabel.Tests
{
    public class ProductImageUploadTests : IDisposable
    {
        private readonly TestDatabase _database = new();

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public async Task An_image_that_cannot_be_decoded_is_refused_with_a_warning()
        {
            Product product = await _database.AddProductAsync("Reserva", 2022);
            // A GIF header that announces 28192 x 29807 px, so it passes the size check and fails to decode.
            byte[] content = "GIF89a not really"u8.ToArray();
            RecordingLogger<ProductController> logger = new();

            IActionResult result;
            using (ApplicationDbContext context = _database.CreateContext())
            {
                ProductController controller = new(context, Options.Create(new Producer()), logger, new RequestBaseUrlProvider(new HttpContextAccessor()));
                using MemoryStream stream = new(content);
                IFormFile file = new FormFile(stream, 0, content.Length, "File", "fake-image.jpg");

                result = await controller.ChangeImage(product.Id, new ImageFileUpload { ProductId = product.Id, File = file });

                Assert.False(controller.ModelState.IsValid);
            }

            Assert.IsType<ViewResult>(result);
            Assert.Equal([LogLevel.Warning], logger.Levels);
            using ApplicationDbContext check = _database.CreateContext();
            Assert.False(await check.Image.AnyAsync(Token));
        }

        public void Dispose() => _database.Dispose();
    }
}
