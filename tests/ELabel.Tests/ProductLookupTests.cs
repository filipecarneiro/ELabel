using ELabel.Data;
using ELabel.Models;
using Microsoft.EntityFrameworkCore;

namespace ELabel.Tests
{
    public class ProductLookupTests : IDisposable
    {
        private const ulong SharedEan = 5605829000849;

        private readonly TestDatabase _database = new();

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Theory]
        [InlineData(new ushort[] { 2024, 2025, 2023 })]
        [InlineData(new ushort[] { 2025, 2023, 2024 })]
        public async Task Ean_shared_by_several_vintages_resolves_to_the_latest(ushort[] insertionOrder)
        {
            Dictionary<ushort, Guid> ids = new();
            foreach (ushort vintage in insertionOrder)
            {
                Product product = await _database.AddProductAsync("Monólogo Avesso", vintage, $"0849-{vintage % 100}", SharedEan);
                ids[vintage] = product.Id;
            }

            using ApplicationDbContext context = _database.CreateContext();

            Assert.Equal(ids[2025], await context.FindLabelProductIdAsync(SharedEan.ToString(), Token));
        }

        [Fact]
        public async Task Ean_of_a_non_vintage_product_loses_to_a_vintage()
        {
            await _database.AddProductAsync("LIV", vintage: null, ean: SharedEan);
            Product vintage = await _database.AddProductAsync("LIV", vintage: 2024, ean: SharedEan);

            using ApplicationDbContext context = _database.CreateContext();

            Assert.Equal(vintage.Id, await context.FindLabelProductIdAsync(SharedEan.ToString(), Token));
        }

        [Fact]
        public async Task Sku_wins_over_an_ean_with_the_same_digits()
        {
            Product byEan = await _database.AddProductAsync("By EAN", 2025, ean: 1234567890123);
            Product bySku = await _database.AddProductAsync("By SKU", 2024, sku: "1234567890123");

            using ApplicationDbContext context = _database.CreateContext();

            Assert.Equal(bySku.Id, await context.FindLabelProductIdAsync("1234567890123", Token));
            Assert.NotEqual(byEan.Id, bySku.Id);
        }

        [Fact]
        public async Task Product_id_resolves_when_there_is_no_sku_or_ean()
        {
            Product product = await _database.AddProductAsync("No codes");

            using ApplicationDbContext context = _database.CreateContext();

            Assert.Equal(product.Id, await context.FindLabelProductIdAsync(product.Id.ToString(), Token));
        }

        [Fact]
        public async Task Unknown_code_resolves_to_nothing()
        {
            await _database.AddProductAsync("Other", 2025, "0849-25", SharedEan);

            using ApplicationDbContext context = _database.CreateContext();

            Assert.Null(await context.FindLabelProductIdAsync("0849-99", Token));
        }

        [Fact]
        public async Task Sku_is_in_use_only_by_another_product()
        {
            Product product = await _database.AddProductAsync("Singular", 2025, "0634-25");

            using ApplicationDbContext context = _database.CreateContext();

            Assert.True(await context.IsSkuInUseAsync("0634-25", Guid.NewGuid(), Token));
            Assert.True(await context.IsSkuInUseAsync("0634-25", cancellationToken: Token));
            Assert.False(await context.IsSkuInUseAsync("0634-25", product.Id, Token));
            Assert.False(await context.IsSkuInUseAsync("0634-24", Guid.NewGuid(), Token));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public async Task Empty_sku_is_never_in_use(string? sku)
        {
            await _database.AddProductAsync("No SKU");

            using ApplicationDbContext context = _database.CreateContext();

            Assert.False(await context.IsSkuInUseAsync(sku, Guid.NewGuid(), Token));
        }

        [Fact]
        public async Task Database_rejects_a_repeated_sku()
        {
            await _database.AddProductAsync("Singular", 2024, "0634-25");

            await Assert.ThrowsAsync<DbUpdateException>(() => _database.AddProductAsync("Singular", 2025, "0634-25"));
        }

        [Fact]
        public async Task Database_accepts_many_products_without_sku()
        {
            await _database.AddProductAsync("First");
            await _database.AddProductAsync("Second");

            using ApplicationDbContext context = _database.CreateContext();

            Assert.Equal(2, await context.Product.CountAsync(Token));
        }

        public void Dispose() => _database.Dispose();
    }
}
