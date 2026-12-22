using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELabel.Data.Migrations
{
    /// <summary>
    /// Only custom ingredients keep translations: a standard one takes its names from the glossary.
    /// A standard ingredient the glossary does not name becomes custom, so its translations are kept and stay editable.
    /// </summary>
    public partial class ClearStandardIngredientTranslations : Migration
    {
        // The names the glossary gave an ingredient when this migration was written; a later glossary must not change what it did.
        private static readonly string[] GlossaryNames =
        [
            "activators for alcoholic and malolactic fermentation",
            "adsorbents",
            "clarifying agents",
            "correction of defects",
            "enzymes",
            "fermentation agents",
            "gases and packaging gases",
            "other practices",
            "aleppo pine resin",
            "ascorbic acid",
            "calcium sulphate",
            "caramel",
            "carbon dioxide",
            "carboxymethylcellulose",
            "citric acid",
            "concentrated grape must",
            "dimethyldicarbonate",
            "egg",
            "egg albumin",
            "egg lysozyme",
            "egg product",
            "egg protein",
            "expedition liqueur",
            "fumaric acid",
            "grapes",
            "gum arabic",
            "lactic acid",
            "malic acid",
            "metatartaric acid",
            "milk",
            "milk casein",
            "milk products",
            "milk protein",
            "potassium polyaspartate",
            "potassium sorbate",
            "sucrose",
            "sugar",
            "sulphites",
            "sulphur dioxide",
            "tartaric acid",
            "tirage liqueur",
            "yeast mannoproteins",
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            string known = string.Join(", ", GlossaryNames.Select(name => $"N'{name}'"));

            migrationBuilder.Sql($"UPDATE [Ingredient] SET [Custom] = 1 WHERE [Custom] = 0 AND LOWER(LTRIM(RTRIM([Name]))) NOT IN ({known});");
            migrationBuilder.Sql("UPDATE [Ingredient] SET [LocalizableStrings] = N'{}' WHERE [Custom] = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The cleared translations are gone and the converted ingredients cannot be told apart, so there is nothing to undo.
        }
    }
}
