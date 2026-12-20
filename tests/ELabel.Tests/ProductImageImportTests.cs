using ELabel.Areas.Admin.Controllers;

namespace ELabel.Tests
{
    public class ProductImageImportTests
    {
        private static readonly byte[] Exported = [0x52, 0x49, 0x46, 0x46, 0x01, 0x02];

        [Fact]
        public void Unchanged_image_keeps_the_existing_sizes()
        {
            Assert.False(ProductController.ShouldReplaceImages([.. Exported], Exported));
        }

        [Fact]
        public void Changed_image_replaces_the_set()
        {
            Assert.True(ProductController.ShouldReplaceImages([0x52, 0x49, 0x46, 0x46, 0x01, 0x03], Exported));
        }

        [Fact]
        public void Image_for_a_product_without_images_is_added()
        {
            Assert.True(ProductController.ShouldReplaceImages(Exported, null));
        }

        [Fact]
        public void Unreadable_image_leaves_the_existing_ones()
        {
            Assert.False(ProductController.ShouldReplaceImages(null, Exported));
        }
    }
}
