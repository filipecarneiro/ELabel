using ELabel.Labels;
using ELabel.Localization;
using ELabel.Models;
using ELabel.Resources;
using ELabel.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text;

namespace ELabel.Tests
{
    public class LabelPdfTests
    {
        public static TheoryData<string> Languages => new("bg es cs da de et el en fr ga hr it lv lt hu mt nl pl pt ro sk sl fi sv".Split(' '));

        [Theory]
        [MemberData(nameof(Languages))]
        public void A_label_renders_as_pdf_a_2u_in_every_official_language(string language)
        {
            byte[] pdf = RenderIn(language);

            string text = Encoding.Latin1.GetString(pdf);
            Assert.StartsWith("%PDF-", text);
            Assert.Contains("<pdfaid:part>2</pdfaid:part>", text);
            Assert.Contains("<pdfaid:conformance>U</pdfaid:conformance>", text);
        }

        [Fact]
        public void The_subject_names_the_ingredients_and_the_nutrition_declaration_in_the_label_language()
        {
            string text = Encoding.UTF8.GetString(RenderIn("pt"));

            Assert.Contains("Ingredientes · Declaração nutricional", text);
        }

        [Fact]
        public void The_author_is_the_configured_producer()
        {
            string text = Encoding.UTF8.GetString(RenderIn("pt", new Producer { Name = "Configured winery" }));

            Assert.Contains("<rdf:li>Configured winery</rdf:li>", text);
            Assert.DoesNotContain("<rdf:li>Test winery</rdf:li>", text);
        }

        [Fact]
        public void Without_a_configured_producer_the_author_is_the_label_operator()
        {
            string text = Encoding.UTF8.GetString(RenderIn("pt"));

            Assert.Contains("<rdf:li>Test winery</rdf:li>", text);
        }

        [Fact]
        public void The_software_is_named_as_creator_and_producer()
        {
            string text = Encoding.UTF8.GetString(RenderIn("pt"));

            Assert.Contains("<xmp:CreatorTool>Open E-Label</xmp:CreatorTool>", text);
            Assert.Contains("<pdf:Producer>Open E-Label</pdf:Producer>", text);
        }

        [Fact]
        public void The_file_is_named_after_the_software_the_sku_and_the_culture_in_lower_case_without_spaces()
        {
            LabelDto label = Label();
            label.Logistics!.Sku = "AD 0610-25";

            Assert.Equal("open-e-label-ad-0610-25-pt-br.pdf", LabelPdf.FileName(label, new CultureInfo("pt-BR")));
        }

        [Fact]
        public void Without_a_sku_the_file_is_named_after_the_product_id()
        {
            LabelDto label = Label();

            Assert.Equal($"open-e-label-{label.Id}-el.pdf", LabelPdf.FileName(label, new CultureInfo("el")));
        }

        [Fact]
        public void The_keywords_are_the_brand_appellation_sku_and_ean_that_are_set()
        {
            LabelDto label = Label();

            Assert.Equal("Test brand, Vinho Verde DOC, 5601234567890", LabelPdf.Keywords(label));
        }

        [Fact]
        public void The_print_image_is_the_smallest_size_with_300_ppi_at_the_standard_size()
        {
            Image[] images = [Sized(241, "1x"), Sized(482, "2x"), Sized(723, "3x"), Sized(964, "4x")];

            Assert.Equal(964, LabelPdf.PrintImage(images, images[0]).Width);
            Assert.Equal(723, LabelPdf.PrintImage(images, Sized(200, "1x")).Width);
        }

        [Fact]
        public void Without_a_size_for_300_ppi_the_print_image_is_the_largest()
        {
            Image[] images = [Sized(241, "1x"), Sized(482, "2x")];

            Assert.Equal(482, LabelPdf.PrintImage(images, images[0]).Width);
        }

        [Theory]
        [InlineData("pt", new[] { "Vinho", "Parcialmente desalcoolizado", "Branco", "Seco", "0,75 l", "5,5 % vol." })]
        [InlineData("en", new[] { "Wine", "Partially de-alcoholised", "White", "Dry", "0.75 l", "5.5 % vol." })]
        public void The_wine_items_follow_the_page_with_the_de_alcoholisation_term_and_colour_on_their_own(string language, string[] expected)
        {
            LabelDto label = Label();
            label.WineInformation = new WineInformation { Category = WineCategory.Wine, Colour = WineColour.White, Dealcoholisation = Dealcoholisation.PartiallyDealcoholised, SugarContent = WineSugarContent.Dry, Alcohol = 5.5f };
            CultureInfo culture = new(language), previous = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentUICulture = culture;
            try
            {
                Assert.Equal(expected, NewLabelPdf().WineItems(label, culture, language));
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }

        private static byte[] RenderIn(string language, Producer? producer = null) =>
            NewLabelPdf(producer).Render(new LabelRead(Label(), []), new CultureInfo(language));

        private static LabelPdf NewLabelPdf(Producer? producer = null)
        {
            ResourceManagerStringLocalizerFactory factory = new(Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance);
            return new LabelPdf(Glossary.LoadEmbedded(), CountryNames.LoadEmbedded(), ProvenancePhrases.LoadEmbedded(),
                new StringLocalizer<SharedResource>(factory), Options.Create(producer ?? new Producer()), new WebRoot(), NullLogger<LabelPdf>.Instance);
        }

        private static LabelDto Label()
        {
            Guid productId = Guid.NewGuid();
            ProductIngredientDto Ingredient(short order, string name, IngredientCategory category, bool allergen)
            {
                Guid id = Guid.NewGuid();
                return new ProductIngredientDto
                {
                    Id = Guid.NewGuid(),
                    ProductId = productId,
                    IngredientId = id,
                    Order = order,
                    Ingredient = new IngredientDto { Id = id, Name = name, Category = category, Allergen = allergen, Custom = false, LocalizableStrings = new() },
                };
            }

            return new LabelDto
            {
                Id = productId,
                Name = "Test wine",
                Title = "Test wine 2025",
                Brand = "Test brand",
                Volume = 0.75f,
                WineInformation = new WineInformation { Category = WineCategory.Wine, Colour = WineColour.White, SugarContent = WineSugarContent.Dry, Alcohol = 12.5f, Appellation = "Vinho Verde DOC" },
                ProductIngredients = [Ingredient(1, "Grapes", IngredientCategory.RawMaterial, false), Ingredient(2, "Sulphites", IngredientCategory.Preservative, true)],
                PackagingGases = PackagingGases.BottledInAProtectiveAtmosphere,
                NutritionInformation = new NutritionInformation { Energy = new Energy(73f), CarbohydrateTotal = 0.3f, CarbohydrateSugar = 0.3f },
                ResponsibleConsumption = new ResponsibleConsumption { WarningDrinkingDuringPregnancy = true, WarningDrinkingBelowLegalAge = true, WarningDrinkingWhenDriving = true },
                Certifications = new Certifications { Organic = true, Vegan = true },
                FoodBusinessOperator = new FoodBusinessOperator { Type = FoodBusinessOperatorType.Bottler, Name = "Test winery", Address = "Rua 1, Porto", BottlingPlace = "Lugar de Baixo, Baião", Code = "PT-12345" },
                AdditionalInformation = "VAT No. PT 500000000",
                PackagingOperator = new PackagingOperator { Role = PackagingOperatorRole.Manufacturer, TradeName = "Bottles™", Name = "Test bottles", Address = "Zona Industrial\nLote 2, Leiria", Contact = "info@bottles.test" },
                Logistics = new Logistics { Ean = 5601234567890, Country = "PT" },
            };
        }

        private static Image Sized(int width, string density) =>
            new() { Id = Guid.NewGuid(), ContentType = "image/png", Content = [], Width = width, Height = width * 2, PixelDensity = density, ProductId = Guid.Empty };

        private sealed class WebRoot : IWebHostEnvironment
        {
            public string WebRootPath { get; set; } = Path.Combine(PipelineTests.RepositoryRoot(), "wwwroot");
            public IFileProvider WebRootFileProvider { get; set; } = new PhysicalFileProvider(Path.Combine(PipelineTests.RepositoryRoot(), "wwwroot"));
            public string ApplicationName { get; set; } = "ELabel";
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
            public string ContentRootPath { get; set; } = "";
            public string EnvironmentName { get; set; } = "Test";
        }
    }
}
