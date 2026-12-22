using ELabel.Data;
using ELabel.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ELabel.Tests
{
    /// <summary>
    /// An in-memory SQLite database that lives as long as the test; it enforces keys and unique indexes.
    /// </summary>
    internal sealed class TestDatabase : IDisposable
    {
        private readonly SqliteConnection _connection = new("DataSource=:memory:;Foreign Keys=True");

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

        /// <summary>
        /// Identity services over this database, configured as the app configures them.
        /// </summary>
        public ServiceProvider CreateIdentityServices()
        {
            ServiceCollection services = new();
            services.AddLogging();
            services.AddDataProtection();
            services.AddHttpContextAccessor();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));
            services.AddELabelIdentity();
            services.AddTransient<DatabaseInitializer>();

            return services.BuildServiceProvider();
        }

        public async Task<Product> AddProductAsync(string name, ushort? vintage = null, string? sku = null, ulong? ean = null)
        {
            Product product = NewProduct(name, vintage, sku, ean);

            using ApplicationDbContext context = CreateContext();
            context.Add(product);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            return product;
        }

        public async Task<Ingredient> AddIngredientAsync(string name, IngredientCategory category = IngredientCategory.Preservative)
        {
            Ingredient ingredient = new()
            {
                Id = Guid.NewGuid(),
                Name = name,
                Category = category,
                Allergen = false,
                Custom = true,
                LocalizableStrings = new LocalizableStrings()
            };

            using ApplicationDbContext context = CreateContext();
            context.Add(ingredient);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);

            return ingredient;
        }

        public async Task AddToLabelAsync(Product product, Ingredient ingredient, short order = 1)
        {
            using ApplicationDbContext context = CreateContext();
            context.Add(new ProductIngredient { Id = Guid.NewGuid(), ProductId = product.Id, IngredientId = ingredient.Id, Order = order });
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        /// <summary>Fills the particulars a label cannot be saved without.</summary>
        public static Product WithParticulars(Product product)
        {
            product.Volume = 0.75f;
            product.WineInformation.Category = WineCategory.Wine;
            product.WineInformation.Alcohol = 12.5f;
            product.FoodBusinessOperator = new FoodBusinessOperator { Type = FoodBusinessOperatorType.Bottler, Address = "Baião, Portugal" };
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
                PackagingOperator = new PackagingOperator(),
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
