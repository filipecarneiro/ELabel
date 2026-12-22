using ELabel.Data;
using ELabel.Localization;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ELabel.Tests
{
    public class DashboardTests : IDisposable
    {
        private static readonly DateOnly Today = new(2026, 12, 22);
        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private readonly TestDatabase _database = new();

        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public async Task A_label_with_its_particulars_energy_named_ingredients_an_image_and_an_ean_is_complete()
        {
            Product product = await AddCompleteProductAsync("Completo");

            DashboardDto dashboard = await ReadAsync();

            Assert.DoesNotContain(dashboard.Incomplete, label => label.Id == product.Id);
        }

        [Fact]
        public async Task A_new_label_lacks_its_particulars_energy_ingredients_image_and_ean()
        {
            Product product = await _database.AddProductAsync("Novo");

            IncompleteLabel label = Assert.Single((await ReadAsync()).Incomplete);

            Assert.Equal(product.Id, label.Id);
            Assert.Equal([LabelGap.NoCategory, LabelGap.NoAlcohol, LabelGap.NoVolume, LabelGap.NoOperator, LabelGap.NoEnergy, LabelGap.NoIngredients, LabelGap.NoImage, LabelGap.NoEan], label.Gaps);
        }

        [Theory]
        [InlineData(FoodBusinessOperatorType.None, "Baião, Portugal")]
        [InlineData(FoodBusinessOperatorType.Bottler, " ")]
        public async Task An_operator_without_an_indication_or_an_address_is_missing(FoodBusinessOperatorType type, string address)
        {
            Product product = await AddCompleteProductAsync("Operador");
            using (ApplicationDbContext context = _database.CreateContext())
            {
                Product stored = await context.Product.SingleAsync(p => p.Id == product.Id, Token);
                stored.FoodBusinessOperator = new FoodBusinessOperator { Type = type, Address = address };
                await context.SaveChangesAsync(Token);
            }

            Assert.Equal([LabelGap.NoOperator], Assert.Single((await ReadAsync()).Incomplete).Gaps);
        }

        [Theory]
        [InlineData(WineCategory.QualitySparklingWine, null, true)]
        [InlineData(WineCategory.QualitySparklingWine, WineSugarContent.Brut, false)]
        [InlineData(WineCategory.SemiSparklingWine, null, false)]
        public async Task A_sparkling_wine_without_its_sugar_content_is_missing_it(WineCategory category, WineSugarContent? sugar, bool missing)
        {
            Product product = await AddCompleteProductAsync("Espumante");
            using (ApplicationDbContext context = _database.CreateContext())
            {
                Product stored = await context.Product.SingleAsync(p => p.Id == product.Id, Token);
                stored.WineInformation.Category = category;
                stored.WineInformation.SugarContent = sugar;
                await context.SaveChangesAsync(Token);
            }

            Assert.Equal(missing, (await ReadAsync()).Incomplete.Any(label => label.Gaps.Contains(LabelGap.NoSugarContent)));
        }

        [Fact]
        public async Task An_ingredient_the_glossary_does_not_name_lists_the_languages_it_lacks()
        {
            Product product = await AddCompleteProductAsync("Traduzir");
            Ingredient custom = await _database.AddIngredientAsync("Uvas da casa", IngredientCategory.RawMaterial);
            using (ApplicationDbContext context = _database.CreateContext())
            {
                Ingredient stored = await context.Ingredient.SingleAsync(i => i.Id == custom.Id, Token);
                stored.LocalizableStrings = new LocalizableStrings { Portuguese = "Uvas da casa", English = "House grapes" };
                await context.SaveChangesAsync(Token);
            }
            await _database.AddToLabelAsync(product, custom, order: 2);

            IncompleteLabel label = Assert.Single((await ReadAsync()).Incomplete);

            Assert.Equal([LabelGap.MissingTranslations], label.Gaps);
            UntranslatedIngredient untranslated = Assert.Single(label.Untranslated);
            Assert.Equal("Uvas da casa", untranslated.Name);
            Assert.Equal(22, untranslated.Languages.Count);
            Assert.DoesNotContain("pt", untranslated.Languages);
            Assert.DoesNotContain("en", untranslated.Languages);
        }

        [Fact]
        public async Task An_e_number_written_as_such_needs_no_translation()
        {
            Product product = await AddCompleteProductAsync("Só E");
            Ingredient additive = await _database.AddIngredientAsync("Aditivo sem nome");
            using (ApplicationDbContext context = _database.CreateContext())
            {
                Ingredient stored = await context.Ingredient.SingleAsync(i => i.Id == additive.Id, Token);
                stored.ENumber = 999;
                await context.SaveChangesAsync(Token);
            }
            await _database.AddToLabelAsync(product, additive, order: 2);

            DashboardDto parentheses = await ReadAsync();
            DashboardDto eNumbers = await ReadAsync(IngredientListForCategoryFormat.ENumber);

            Assert.Contains(parentheses.Incomplete, label => label.Id == product.Id);
            Assert.DoesNotContain(eNumbers.Incomplete, label => label.Id == product.Id);
        }

        [Fact]
        public async Task The_counts_and_the_recent_changes_come_newest_first()
        {
            Product older = await _database.AddProductAsync("Antigo");
            Product newer = await _database.AddProductAsync("Recente");
            await _database.AddIngredientAsync("Sulfitos");
            await _database.AddIngredientAsync("Casta própria");
            using (ApplicationDbContext context = _database.CreateContext())
            {
                await context.Ingredient.Where(i => i.Name == "Sulfitos").ExecuteUpdateAsync(s => s.SetProperty(i => i.Custom, false), Token);
            }
            using (ApplicationDbContext context = _database.CreateContext())
            {
                await context.Product.Where(p => p.Id == older.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.UpdatedOn, DateTime.UtcNow.AddDays(-3)), Token);
            }

            DashboardDto dashboard = await ReadAsync();

            Assert.Equal(2, dashboard.Products);
            Assert.Equal(2, dashboard.Ingredients);
            Assert.Equal(1, dashboard.CustomIngredients);
            Assert.Equal([newer.Id, older.Id], dashboard.RecentlyChanged.Select(p => p.Id));
        }

        [Fact]
        public async Task The_most_visited_labels_count_the_last_30_days_and_keep_the_total()
        {
            Product quiet = await _database.AddProductAsync("Calmo");
            Product popular = await _database.AddProductAsync("Popular");
            Product forgotten = await _database.AddProductAsync("Esquecido");
            using (ApplicationDbContext context = _database.CreateContext())
            {
                context.LabelVisit.AddRange(
                    new LabelVisit { ProductId = popular.Id, Day = Today, Count = 5 },
                    new LabelVisit { ProductId = popular.Id, Day = Today.AddDays(-29), Count = 2 },
                    new LabelVisit { ProductId = quiet.Id, Day = Today.AddDays(-1), Count = 1 },
                    new LabelVisit { ProductId = quiet.Id, Day = Today.AddDays(-30), Count = 40 },
                    new LabelVisit { ProductId = forgotten.Id, Day = Today.AddDays(-90), Count = 9 });
                await context.SaveChangesAsync(Token);
            }

            DashboardDto dashboard = await ReadAsync();

            Assert.Equal([(popular.Id, 7, 7), (quiet.Id, 1, 41)], dashboard.MostVisited.Select(v => (v.Id, v.Recent, v.Total)));
            Assert.Equal(8, dashboard.RecentVisits);
            Assert.Equal(57, dashboard.TotalVisits);
        }

        [Fact]
        public async Task The_chart_adds_up_the_visits_of_each_of_the_last_12_months()
        {
            Product product = await _database.AddProductAsync("Mensal");
            using (ApplicationDbContext context = _database.CreateContext())
            {
                context.LabelVisit.AddRange(
                    new LabelVisit { ProductId = product.Id, Day = Today, Count = 3 },
                    new LabelVisit { ProductId = product.Id, Day = new DateOnly(2026, 12, 1), Count = 2 },
                    new LabelVisit { ProductId = product.Id, Day = new DateOnly(2026, 11, 30), Count = 4 },
                    new LabelVisit { ProductId = product.Id, Day = new DateOnly(2026, 1, 15), Count = 6 },
                    new LabelVisit { ProductId = product.Id, Day = new DateOnly(2025, 12, 31), Count = 50 });
                await context.SaveChangesAsync(Token);
            }

            DashboardDto dashboard = await ReadAsync();

            Assert.Equal(12, dashboard.Monthly.Count);
            Assert.Equal(new DateOnly(2026, 1, 1), dashboard.Monthly[0].Month);
            Assert.Equal((new DateOnly(2026, 12, 1), 5), (dashboard.Monthly[^1].Month, dashboard.Monthly[^1].Count));
            Assert.Equal([6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 4, 5], dashboard.Monthly.Select(m => m.Count));
        }

        private async Task<Product> AddCompleteProductAsync(string name)
        {
            Product product = TestDatabase.NewProduct(name, sku: name, ean: 5601234567890);
            product.NutritionInformation.Energy = new Energy(68f);
            product.Volume = 0.75f;
            product.WineInformation.Category = WineCategory.Wine;
            product.WineInformation.Alcohol = 12.5f;
            product.FoodBusinessOperator = new FoodBusinessOperator { Type = FoodBusinessOperatorType.Bottler, Address = "Baião, Portugal" };
            Ingredient casein = await _database.AddIngredientAsync("Milk casein", IngredientCategory.ClarifyingAgent);

            using (ApplicationDbContext context = _database.CreateContext())
            {
                context.Add(product);
                context.Add(new Image { Id = Guid.NewGuid(), ProductId = product.Id, ContentType = "image/webp", Content = [0], Width = 500, Height = 1000, PixelDensity = "1x" });
                await context.SaveChangesAsync(Token);
            }
            await _database.AddToLabelAsync(product, casein);

            return product;
        }

        private async Task<DashboardDto> ReadAsync(IngredientListForCategoryFormat format = IngredientListForCategoryFormat.Parentheses)
        {
            using ApplicationDbContext context = _database.CreateContext();
            DashboardReader reader = new(context, Embedded, Options.Create(new Producer { IngredientListFormat = format }));

            return await reader.ReadAsync(Today, Token);
        }

        public void Dispose() => _database.Dispose();
    }
}
