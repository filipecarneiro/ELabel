using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELabel.Data.Migrations
{
    /// <inheritdoc />
    public partial class RestrictIngredientDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductIngredient_Ingredient_IngredientId",
                table: "ProductIngredient");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductIngredient_Ingredient_IngredientId",
                table: "ProductIngredient",
                column: "IngredientId",
                principalTable: "Ingredient",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductIngredient_Ingredient_IngredientId",
                table: "ProductIngredient");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductIngredient_Ingredient_IngredientId",
                table: "ProductIngredient",
                column: "IngredientId",
                principalTable: "Ingredient",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
