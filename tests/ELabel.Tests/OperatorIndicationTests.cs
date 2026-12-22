using ELabel.Areas.Admin.Controllers;
using ELabel.Localization;
using ELabel.Mappings;
using ELabel.Models;
using ELabel.ViewModels;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ELabel.Tests
{
    public partial class OperatorIndicationTests
    {
        private static readonly Glossary Embedded = Glossary.LoadEmbedded();

        public static TheoryData<string> Languages() => new(JsonDocument.Parse(File.ReadAllText(FixturePath())).RootElement.GetProperty("versions").EnumerateObject().Select(language => language.Name));

        [Theory]
        [MemberData(nameof(Languages))]
        public void The_contract_bottling_indications_are_the_wording_of_the_act(string language)
        {
            JsonElement fixture = JsonDocument.Parse(File.ReadAllText(FixturePath())).RootElement;
            bool bottlerFirst = fixture.GetProperty("bottlerFirst").EnumerateArray().Any(item => item.GetString() == language);
            string[] versions = fixture.GetProperty("versions").GetProperty(language).EnumerateArray().Select(item => item.GetString()!).ToArray();

            Assert.Equal(Fill(versions[0], ["client"]), Embedded.GetOfficial(ContractBottling.ForTerm, language));
            Assert.Equal(Fill(versions[1], bottlerFirst ? ["bottler", "client"] : ["client", "bottler"]), Embedded.GetOfficial(ContractBottling.ForByTerm, language));
        }

        [Fact]
        public void Irish_takes_the_English_indications_as_2019_33_has_no_Irish_version()
        {
            Assert.Equal(Embedded.GetOfficial(ContractBottling.ForByTerm, "en"), Embedded.GetOfficial(ContractBottling.ForByTerm, "ga"));
            Assert.NotNull(Embedded.FindTerm(ContractBottling.ForByTerm)!.Languages["ga"].Note);
        }

        [Theory]
        [InlineData("pt", "Engarrafadora", "engarrafado para Quinta por Engarrafadora")]
        [InlineData("pt", null, "engarrafado para Quinta")]
        [InlineData("it", "Imbottigliatore", "imbottigliato da Imbottigliatore per conto di Quinta")]
        [InlineData("hu", null, "Quinta számára palackozva")]
        [InlineData("fi", "Pullottamo", "Quinta:lle pullottanut Pullottamo")]
        public void Contract_bottling_puts_the_client_and_the_bottler_where_the_language_does(string language, string? bottler, string expected)
        {
            Assert.Equal(expected, ContractBottling.Compose(Embedded, language, " Quinta ", bottler));
        }

        [Fact]
        public void A_contract_bottled_wine_is_headed_by_the_indication_naming_both_with_the_bottler_below()
        {
            FoodBusinessOperator client = new() { Type = FoodBusinessOperatorType.BottledFor, Name = "Quinta", Address = "Baião, Portugal", BottlerName = "Engarrafadora", BottlerAddress = "Amarante, Portugal" };

            LabelContact block = Assert.Single(PackagingOperatorTests.Blocks(Label(client), "pt"));

            Assert.Equal(["engarrafado para Quinta por Engarrafadora"], block.Headings);
            Assert.Equal(["Quinta", "Baião, Portugal"], block.IdentityLines);
            Assert.Equal(["Engarrafadora", "Amarante, Portugal"], block.Bottler!.IdentityLines);
        }

        [Theory]
        [InlineData(FoodBusinessOperatorType.Bottler, "fr", "ES", "Place of bottling\u00a0: Valença, Espagne")]
        [InlineData(FoodBusinessOperatorType.Packager, "pt", null, "Place of packaging: Valença")]
        public void The_place_of_bottling_is_introduced_and_names_the_other_Member_State(FoodBusinessOperatorType type, string language, string? country, string expected)
        {
            FoodBusinessOperator bottler = new() { Type = type, Name = "Quinta", BottlingPlace = " Valença ", BottlingCountry = country };

            Assert.Equal(expected, Assert.Single(PackagingOperatorTests.Blocks(Label(bottler), language)).Place);
        }

        [Fact]
        public void The_code_of_Article_46_5_stays_in_the_operator_block()
        {
            FoodBusinessOperator bottler = new() { Type = FoodBusinessOperatorType.Bottler, Code = "PT-12345" };

            Assert.Equal("PT-12345", Assert.Single(PackagingOperatorTests.Blocks(Label(bottler), "en")).Code);
        }

        [Theory]
        [InlineData("Engarrafadora", null, null, null, nameof(FoodBusinessOperator.BottlerAddress))]
        [InlineData(null, null, null, "ES", nameof(FoodBusinessOperator.BottlingPlace))]
        [InlineData("Engarrafadora", "Amarante", "Valença", "ES", null)]
        [InlineData(null, null, null, null, null)]
        public void A_named_bottler_needs_an_address_and_a_Member_State_needs_its_place(string? bottlerName, string? bottlerAddress, string? place, string? country, string? member)
        {
            FoodBusinessOperator client = new() { Type = FoodBusinessOperatorType.BottledFor, Address = "Baião", BottlerName = bottlerName, BottlerAddress = bottlerAddress, BottlingPlace = place, BottlingCountry = country };

            List<ValidationResult> results = [];
            Validator.TryValidateObject(client, new ValidationContext(client), results, validateAllProperties: true);

            Assert.Equal(member is null ? [] : [member], results.SelectMany(result => result.MemberNames));
        }

        [Theory]
        [InlineData(FoodBusinessOperatorType.BottledFor, "Engarrafadora")]
        [InlineData(FoodBusinessOperatorType.Bottler, null)]
        public void Saving_keeps_the_bottler_only_for_contract_bottling(FoodBusinessOperatorType type, string? kept)
        {
            FoodBusinessOperator form = new() { Type = type, BottlerName = "Engarrafadora", BottlerAddress = "Amarante", BottlingPlace = "Valença" };
            Product product = TestDatabase.NewProduct("Edited", 2025, "EDITED-25");
            WineProductEditDto edit = product.ToEditDto();
            edit.FoodBusinessOperator = form;
            ProductExcelDto row = product.ToExcelDto();
            row.FoodBusinessOperator = form;

            edit.ApplyTo(product);

            foreach (FoodBusinessOperator saved in new[] { product.FoodBusinessOperator, row.ToProduct().FoodBusinessOperator })
                Assert.Equal((kept, kept is null ? null : "Amarante", "Valença"), (saved.BottlerName, saved.BottlerAddress, saved.BottlingPlace));
            Assert.Equal("Engarrafadora", form.BottlerName);
        }

        [Theory]
        [InlineData(PackagingOperatorRole.Importer, false, true)]
        [InlineData(PackagingOperatorRole.Importer, true, true)]
        [InlineData(PackagingOperatorRole.Manufacturer, true, false)]
        public void An_importer_gives_its_trade_name_or_trademark_even_when_it_is_the_operator(PackagingOperatorRole role, bool sameAsOperator, bool error)
        {
            PackagingOperator packaging = new() { Role = role, SameAsOperator = sameAsOperator, Name = "Importer", Address = "Avenida 2, Lisboa" };

            List<ValidationResult> results = [];
            Validator.TryValidateObject(packaging, new ValidationContext(packaging), results, validateAllProperties: true);

            Assert.Equal(error, results.Any(result => result.MemberNames.Contains(nameof(PackagingOperator.TradeName))));
        }

        [Fact]
        public void The_trade_name_follows_the_name_in_a_shared_block_and_in_a_block_of_its_own()
        {
            FoodBusinessOperator importer = new() { Type = FoodBusinessOperatorType.Importer, Name = "Importadora", Address = "Avenida 2, Lisboa" };
            PackagingOperator shared = new() { Role = PackagingOperatorRole.Importer, SameAsOperator = true, TradeName = "Vinhos™" };
            PackagingOperator own = new() { Role = PackagingOperatorRole.Importer, Name = "Other", TradeName = "Other™", Address = "Rua 3, Faro" };

            Assert.Equal(["Importadora", "Vinhos™", "Avenida 2, Lisboa"], Assert.Single(PackagingOperatorTests.Blocks(Label(importer, shared), "en")).IdentityLines);
            Assert.Equal(["Other", "Other™", "Rua 3, Faro"], PackagingOperatorTests.Blocks(Label(importer, own), "en")[1].IdentityLines);
        }

        [Fact]
        public void The_additional_information_moves_to_the_product_and_keeps_its_Excel_column()
        {
            Product product = TestDatabase.WithParticulars(TestDatabase.NewProduct("Noted", 2025, "NOTED-25"));
            product.AdditionalInformation = "VAT No. PT 500000000";

            ProductExcelDto row = product.ToExcelDto();

            Assert.Equal("VAT No. PT 500000000", row.ToProduct().AdditionalInformation);
            Assert.Equal("FBOAdditionalInfo", typeof(ProductExcelDto).GetProperty(nameof(ProductExcelDto.AdditionalInformation))!.GetCustomAttributes(typeof(Ganss.Excel.ColumnAttribute), false).Cast<Ganss.Excel.ColumnAttribute>().Single().Name);
            Assert.Empty(ProductController.ValidateImportedProducts([row]));
        }

        private static LabelDto Label(FoodBusinessOperator foodBusinessOperator, PackagingOperator? packagingOperator = null) =>
            new() { Id = Guid.NewGuid(), Name = "Quinta wine", FoodBusinessOperator = foodBusinessOperator, PackagingOperator = (packagingOperator ?? new()).Resolve(foodBusinessOperator) };

        private static string Fill(string text, string[] roles)
        {
            string term = text.Trim('„', '“', '”', '«', '»', '‘', '’', '\u201c').Trim();
            int index = 0;
            term = Gap().Replace(term, match => "{" + roles[index++] + "}" + (match.Groups[1].Success ? ":lle" : ""));
            return term.Contains("{client}") ? term : term + " {client}";
        }

        // A placeholder as each language prints it: '(…)', '[…]', '(..)', and the Finnish '(…lle)'.
        [GeneratedRegex(@"[\[(](?:…|\.\.)(lle)?[\])]")]
        private static partial Regex Gap();

        private static string FixturePath() =>
            Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-contract-bottling.json");
    }
}
