using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELabel.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPackagingOperator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FBOContact",
                table: "Product",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PackagingOperatorAddress",
                table: "Product",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PackagingOperatorContact",
                table: "Product",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PackagingOperatorName",
                table: "Product",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PackagingOperatorRole",
                table: "Product",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "PackagingOperatorSameAsFBO",
                table: "Product",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FBOContact",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "PackagingOperatorAddress",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "PackagingOperatorContact",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "PackagingOperatorName",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "PackagingOperatorRole",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "PackagingOperatorSameAsFBO",
                table: "Product");
        }
    }
}
