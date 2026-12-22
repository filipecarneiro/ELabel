using ELabel.Areas.Admin.Controllers;
using ELabel.Labels;
using ELabel.Localization;
using ELabel.Mappings;
using ELabel.Models;
using ELabel.ViewModels;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace ELabel.Tests
{
    public class PackagingOperatorTests
    {
        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        private static readonly FoodBusinessOperator Winery = new() { Type = FoodBusinessOperatorType.ProducerAndBottler, Name = "Quinta", Address = "Rua 1, Porto", Contact = "+351 220 000 000" };

        [Theory]
        [InlineData("manufacturer", 0)]
        [InlineData("importer", 1)]
        public void Every_language_names_the_operator_by_the_term_article_3_1_defines(string term, int index)
        {
            JsonElement fixture = ReadFixture();
            Dictionary<string, string[]> defined = fixture.GetProperty("defined").Deserialize<Dictionary<string, string[]>>()!;
            Dictionary<string, string[]> nominative = fixture.GetProperty("nominative").Deserialize<Dictionary<string, string[]>>()!;
            GlossaryTerm entry = Embedded.Terms[term];

            Assert.Equal("reg-2025-40-art-3-1", entry.Source);
            Assert.Equal(24, entry.Languages.Count);
            Assert.All(entry.Languages, language =>
                Assert.Equal(nominative.GetValueOrDefault(language.Key)?[index] ?? defined[language.Key][index], language.Value.OfficialText));
        }

        [Fact]
        public void Only_czech_and_finnish_give_way_to_the_nominative_with_a_note()
        {
            Assert.Equal("výrobce", Embedded.FindOfficial("manufacturer", "cs"));
            Assert.Equal("maahantuoja", Embedded.FindOfficial("importer", "fi"));
            Assert.Equal(["cs", "fi"], Embedded.Terms["manufacturer"].Languages.Where(language => language.Value.Note is not null).Select(language => language.Key).Order());
        }

        [Theory]
        [InlineData(PackagingOperatorRole.Manufacturer, "pt", "Fabricante")]
        [InlineData(PackagingOperatorRole.Manufacturer, "ga", "monaróir")]
        [InlineData(PackagingOperatorRole.Importer, "de", "Importeur")]
        public void A_role_takes_the_term_of_its_definition(PackagingOperatorRole role, string language, string official)
        {
            Assert.Equal(official, Embedded.GetOfficial(PackagingOperatorTerms.GlossaryTerm(role)!, language));
        }

        [Fact]
        public void Every_role_but_none_names_a_term()
        {
            Assert.Null(PackagingOperatorTerms.GlossaryTerm(PackagingOperatorRole.None));
            Assert.All(Enum.GetValues<PackagingOperatorRole>().Where(role => role != PackagingOperatorRole.None), role =>
                Assert.NotNull(PackagingOperatorTerms.GlossaryTerm(role)));
        }

        [Fact]
        public void The_same_company_shows_the_food_business_operator_details()
        {
            PackagingOperator packaging = new() { Role = PackagingOperatorRole.Manufacturer, SameAsOperator = true, Name = "Left over", Address = "Old address" };

            PackagingOperator shown = packaging.Resolve(Winery);

            Assert.Equal((PackagingOperatorRole.Manufacturer, "Quinta", "Rua 1, Porto", "+351 220 000 000"), (shown.Role, shown.Name, shown.Address, shown.Contact));
            Assert.Equal("Left over", packaging.Name);
        }

        [Fact]
        public void Another_company_shows_its_own_details()
        {
            PackagingOperator packaging = new() { Role = PackagingOperatorRole.Importer, Name = "Importer", Address = "Avenida 2, Lisboa", Contact = "https://importer.test" };

            PackagingOperator shown = packaging.Resolve(Winery);

            Assert.Equal(("Importer", "Avenida 2, Lisboa", "https://importer.test"), (shown.Name, shown.Address, shown.Contact));
            Assert.NotSame(packaging, shown);
        }

        [Theory]
        [InlineData(PackagingOperatorRole.None, "Name", "Address", false)]
        [InlineData(PackagingOperatorRole.Manufacturer, null, null, false)]
        [InlineData(PackagingOperatorRole.Manufacturer, "Name", null, true)]
        [InlineData(PackagingOperatorRole.Importer, null, "Address", true)]
        public void The_block_shows_only_with_a_role_and_a_name_or_address(PackagingOperatorRole role, string? name, string? address, bool shown)
        {
            Assert.Equal(shown, new PackagingOperator { Role = role, Name = name, Address = address }.IsShown());
        }

        [Fact]
        public void Its_own_details_need_a_name_and_a_postal_address()
        {
            PackagingOperator packaging = new() { Role = PackagingOperatorRole.Manufacturer };

            List<ValidationResult> results = [];
            Validator.TryValidateObject(packaging, new ValidationContext(packaging), results, validateAllProperties: true);

            Assert.Equal([nameof(PackagingOperator.Name), nameof(PackagingOperator.Address)], results.SelectMany(result => result.MemberNames));
        }

        [Theory]
        [InlineData(PackagingOperatorRole.None, false)]
        [InlineData(PackagingOperatorRole.Manufacturer, true)]
        public void A_shared_contact_needs_the_operator_address(PackagingOperatorRole role, bool error)
        {
            PackagingOperator packaging = new() { Role = role, SameAsOperator = true };

            Assert.Equal(error, packaging.SameAsOperatorError(new FoodBusinessOperator { Name = "Quinta" }) is not null);
            Assert.Null(packaging.SameAsOperatorError(Winery));
        }

        [Fact]
        public void An_imported_row_sharing_the_operator_without_its_address_is_reported()
        {
            Product product = TestDatabase.NewProduct("Shared", 2025, "SHARED-25");
            product.PackagingOperator = new PackagingOperator { Role = PackagingOperatorRole.Manufacturer, SameAsOperator = true };

            List<string> errors = ProductController.ValidateImportedProducts([product.ToExcelDto()]);

            Assert.Equal("Row 2 ('Shared'): The packaging manufacturer is the same as the food business operator, so give the operator's address.", Assert.Single(errors));
        }

        [Fact]
        public void A_duplicate_gets_its_own_copy_of_the_packaging_operator()
        {
            Product product = TestDatabase.NewProduct("Original", 2025, "ORIGINAL-25");
            product.PackagingOperator = new PackagingOperator { Role = PackagingOperatorRole.Manufacturer, Name = "Bottles" };

            Product copy = product.DeepCopy();
            copy.PackagingOperator.Name = "Other";

            Assert.Equal((PackagingOperatorRole.Manufacturer, "Bottles"), (product.PackagingOperator.Role, product.PackagingOperator.Name));
        }

        [Fact]
        public void An_operator_without_name_or_address_has_no_heading()
        {
            Assert.False(new LabelContact(["bottled by"], null, " ", "info@quinta.test").HasNameOrAddress);
            Assert.Equal(["Zona Industrial", "Lote 2, Leiria"], new LabelContact([], null, "Zona Industrial\r\n\r\n Lote 2, Leiria ", null).AddressLines);
        }

        [Fact]
        public void The_same_company_makes_one_block_headed_by_both_indications()
        {
            LabelDto label = Label(new PackagingOperator { Role = PackagingOperatorRole.Manufacturer, SameAsOperator = true });

            LabelContact block = Assert.Single(Blocks(label, "pt"));

            Assert.Equal(["produzido e engarrafado por", "Fabricante"], block.Headings);
            Assert.Equal(("Quinta", "Rua 1, Porto", "+351 220 000 000"), (block.Name, block.Address, block.Contact));
        }

        [Fact]
        public void Another_company_makes_a_block_of_its_own_after_the_operator()
        {
            LabelDto label = Label(new PackagingOperator { Role = PackagingOperatorRole.Importer, Name = "Importer", Address = "Avenida 2, Lisboa" });

            IReadOnlyList<LabelContact> blocks = Blocks(label, "en");

            Assert.Equal([["produced and bottled by"], ["importer"]], blocks.Select(block => block.Headings.ToArray()));
            Assert.Equal("Importer", blocks[1].Name);
        }

        [Fact]
        public void Without_a_role_only_the_operator_block_remains()
        {
            Assert.Single(Blocks(Label(new PackagingOperator { SameAsOperator = true }), "en"));
        }

        internal static IReadOnlyList<LabelContact> Blocks(LabelDto label, string language) =>
            LabelOperators.Blocks(label, Embedded, key => key, CountryNames.LoadEmbedded(), language);

        private static LabelDto Label(PackagingOperator packagingOperator) =>
            new() { Id = Guid.NewGuid(), Name = "Quinta wine", FoodBusinessOperator = Winery, PackagingOperator = packagingOperator.Resolve(Winery) };

        private static JsonElement ReadFixture() =>
            JsonDocument.Parse(File.ReadAllText(Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-ppwr-operators.json"))).RootElement;
    }
}
