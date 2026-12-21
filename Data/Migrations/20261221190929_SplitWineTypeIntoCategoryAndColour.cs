using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELabel.Data.Migrations
{
    /// <inheritdoc />
    public partial class SplitWineTypeIntoCategoryAndColour : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WineCategory",
                table: "Product",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WineColour",
                table: "Product",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WineDealcoholisation",
                table: "Product",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WineGrowingZone",
                table: "Product",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WineProtectedIndication",
                table: "Product",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // White, red, rosé and orange were wines of point (1); sparkling was point (4) and fortified the liqueur wine of point (3).
            migrationBuilder.Sql("""
                UPDATE Product SET
                    WineCategory = CASE WineType WHEN 4 THEN 4 WHEN 5 THEN 3 ELSE 1 END,
                    WineColour = CASE WineType WHEN 1 THEN 1 WHEN 2 THEN 2 WHEN 3 THEN 3 WHEN 6 THEN 4 END
                WHERE WineType IS NOT NULL
                """);

            migrationBuilder.DropColumn(
                name: "WineType",
                table: "Product");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WineType",
                table: "Product",
                type: "int",
                nullable: true);

            // A category the old type cannot name, or a colour on a sparkling or liqueur wine, is lost.
            migrationBuilder.Sql("""
                UPDATE Product SET WineType =
                    CASE WineCategory
                        WHEN 4 THEN 4
                        WHEN 3 THEN 5
                        WHEN 1 THEN CASE WineColour WHEN 1 THEN 1 WHEN 2 THEN 2 WHEN 3 THEN 3 WHEN 4 THEN 6 END
                    END
                """);

            migrationBuilder.DropColumn(
                name: "WineCategory",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "WineColour",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "WineDealcoholisation",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "WineGrowingZone",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "WineProtectedIndication",
                table: "Product");
        }
    }
}
