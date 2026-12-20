using ELabel.Data;
using ELabel.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ELabel.Tests
{
    /// <summary>
    /// An in-memory SQLite database that lives as long as the test; it enforces keys and unique indexes.
    /// </summary>
    internal sealed class TestDatabase : IDisposable
    {
        private readonly SqliteConnection _connection = new("DataSource=:memory:");

        public TestDatabase()
        {
            _connection.Open();

            using ApplicationDbContext context = CreateContext();
            context.Database.EnsureCreated();
        }

        public ApplicationDbContext CreateContext()
        {
            DbContextOptions<ApplicationDbContext> options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(_connection)
                .Options;

            return new ApplicationDbContext(options, new HttpContextAccessor());
        }

        public async Task<Product> AddProductAsync(string name, ushort? vintage = null, string? sku = null, ulong? ean = null)
        {
            Product product = NewProduct(name, vintage, sku, ean);

            using ApplicationDbContext context = CreateContext();
            context.Add(product);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            return product;
        }

        public static Product NewProduct(string name, ushort? vintage = null, string? sku = null, ulong? ean = null)
        {
            return new Product
            {
                Id = Guid.NewGuid(),
                Name = name,
                Kind = ProductKind.Wine,
                WineInformation = new WineInformation { Vintage = vintage },
                PackagingGases = PackagingGases.None,
                NutritionInformation = new NutritionInformation(),
                ResponsibleConsumption = new ResponsibleConsumption(),
                Certifications = new Certifications(),
                FoodBusinessOperator = new FoodBusinessOperator(),
                Logistics = new Logistics { Sku = sku, Ean = ean },
                Portability = new Portability(),
                CreatedOn = DateTime.UtcNow,
                CreatedBy = "test",
                UpdatedOn = DateTime.UtcNow,
                UpdatedBy = "test"
            };
        }

        public void Dispose() => _connection.Dispose();
    }
}
