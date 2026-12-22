using ELabel.Areas.Admin.Controllers;
using ELabel.Data;
using ELabel.Extensions;
using ELabel.Localization;
using ELabel.Models;
using ELabel.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using System.Xml.Linq;

namespace ELabel.Tests
{
    public class IngredientCategoryTests : IDisposable
    {
        // Categories that are not legal category names: raw materials and other ingredients are listed without one.
        private static readonly IngredientCategory[] Unlabelled = [IngredientCategory.Other, IngredientCategory.RawMaterial];

        private static readonly Dictionary<string, Dictionary<string, string>> Official = ReadOfficialNames();

        private readonly TestDatabase _database = new();

        public static TheoryData<string> Languages => new(Official.Keys);

        [Fact]
        public void Every_current_category_carries_an_official_name()
        {
            IEnumerable<string?> labelled = Enum.GetValues<IngredientCategory>()
                .Where(category => !Unlabelled.Contains(category) && !IngredientCategories.Retired.Contains(category))
                .Select(category => EnumHelper.GetDisplayName(category));

            Assert.Equal(Official["en"].Keys.Order(), labelled.Order());
        }

        [Theory]
        [MemberData(nameof(Languages))]
        public void The_label_shows_the_official_name_in_each_language(string language)
        {
            Glossary glossary = Glossary.LoadEmbedded();

            foreach ((string category, string officialName) in Official[language])
            {
                string? shown = glossary.FindOfficial(category, language);
                string expected = RunningText.Of(FirstWording.Of(officialName), language);
                Assert.True(shown == expected, $"{language} '{category}': shows '{shown}', the law says '{officialName}'");
            }
        }

        [Fact]
        public void A_retired_category_keeps_a_translation_in_every_language()
        {
            foreach (string language in Official.Keys)
            {
                Dictionary<string, string> translations = ReadResx(language == "en" ? "SharedResource.resx" : $"SharedResource.{language}.resx");

                foreach (IngredientCategory retired in IngredientCategories.Retired)
                    Assert.True(translations.ContainsKey(EnumHelper.GetDisplayName(retired)!), $"{language} lacks '{retired}'");
            }
        }

        [Fact]
        public void A_retired_category_is_offered_only_to_an_ingredient_that_has_it()
        {
            Assert.False(IngredientCategorySelectList.IsOffered(IngredientCategory.EnrichmentSubstance, current: null));
            Assert.False(IngredientCategorySelectList.IsOffered(IngredientCategory.EnrichmentSubstance, IngredientCategory.Preservative));
            Assert.True(IngredientCategorySelectList.IsOffered(IngredientCategory.EnrichmentSubstance, IngredientCategory.EnrichmentSubstance));
            Assert.True(IngredientCategorySelectList.IsOffered(IngredientCategory.Adsorbents, current: null));
        }

        [Fact]
        public async Task A_new_ingredient_cannot_take_a_retired_category()
        {
            using ApplicationDbContext context = _database.CreateContext();
            IngredientController controller = new IngredientController(context, NullLogger<IngredientController>.Instance).WithTempData();

            IActionResult result = await controller.Create(NewDto("Sucrose", IngredientCategory.EnrichmentSubstance));

            Assert.IsType<ViewResult>(result);
            Assert.True(controller.ModelState.ContainsKey(nameof(IngredientDto.Category)));
            Assert.Empty(context.Ingredient);
        }

        [Fact]
        public async Task An_ingredient_keeps_its_retired_category_when_edited()
        {
            Ingredient sucrose = await _database.AddIngredientAsync("Sucrose", IngredientCategory.EnrichmentSubstance);
            using ApplicationDbContext context = _database.CreateContext();
            IngredientController controller = new IngredientController(context, NullLogger<IngredientController>.Instance).WithTempData();

            IngredientDto dto = NewDto("Sucrose (beet)", IngredientCategory.EnrichmentSubstance);
            dto.Id = sucrose.Id;
            IActionResult result = await controller.Edit(sucrose.Id, dto);

            Assert.IsType<RedirectToActionResult>(result);
        }

        private static IngredientDto NewDto(string name, IngredientCategory category) => new()
        {
            Id = Guid.Empty,
            Name = name,
            Category = category,
            Allergen = false,
            Custom = true,
            LocalizableStrings = new LocalizableStrings()
        };

        private static Dictionary<string, Dictionary<string, string>> ReadOfficialNames()
        {
            string path = Path.Combine(PipelineTests.RepositoryRoot(), "tests", "ELabel.Tests", "Data", "official-ingredient-categories.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

            return document.RootElement.GetProperty("names").Deserialize<Dictionary<string, Dictionary<string, string>>>()!;
        }

        private static Dictionary<string, string> ReadResx(string fileName)
        {
            XDocument resx = XDocument.Load(Path.Combine(PipelineTests.RepositoryRoot(), "Resources", fileName));

            return resx.Root!.Elements("data").ToDictionary(data => (string)data.Attribute("name")!, data => (string?)data.Element("value") ?? "");
        }

        public void Dispose() => _database.Dispose();
    }
}
