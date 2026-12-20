using ELabel.Models;
using ELabel.ViewModels;

namespace ELabel.Mappings
{
    public static class IngredientMappings
    {
        public static IngredientDto ToDto(this Ingredient ingredient)
        {
            return new IngredientDto
            {
                Id = ingredient.Id,
                Name = ingredient.Name,
                Category = ingredient.Category,
                ENumber = ingredient.ENumber,
                Allergen = ingredient.Allergen,
                Custom = ingredient.Custom,
                LocalizableStrings = ingredient.LocalizableStrings
            };
        }

        public static Ingredient ToIngredient(this IngredientDto ingredientDto)
        {
            return new Ingredient
            {
                Id = ingredientDto.Id,
                Name = ingredientDto.Name,
                Category = ingredientDto.Category,
                ENumber = ingredientDto.ENumber,
                Allergen = ingredientDto.Allergen,
                Custom = ingredientDto.Custom,
                LocalizableStrings = ingredientDto.LocalizableStrings
            };
        }

        public static IngredientExcelDto ToExcelDto(this Ingredient ingredient)
        {
            return new IngredientExcelDto
            {
                Id = ingredient.Id,
                Name = ingredient.Name,
                Category = ingredient.Category,
                ENumber = ingredient.ENumber,
                Allergen = ingredient.Allergen,
                Custom = ingredient.Custom,
                LocalizableStrings = ingredient.LocalizableStrings
            };
        }

        public static Ingredient ToIngredient(this IngredientExcelDto excelDto)
        {
            return new Ingredient
            {
                Id = excelDto.Id,
                Name = excelDto.Name,
                Category = excelDto.Category,
                ENumber = excelDto.ENumber,
                Allergen = excelDto.Allergen,
                Custom = excelDto.Custom,
                LocalizableStrings = excelDto.LocalizableStrings
            };
        }
    }
}
