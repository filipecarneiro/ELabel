using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ELabel.Data.Migrations
{
    /// <inheritdoc />
    public partial class OperatorBottlingAndTradeName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FBOAdditionalInfo",
                table: "Product",
                newName: "AdditionalInformation");

            migrationBuilder.AlterColumn<string>(
                name: "FBOAddress",
                table: "Product",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PackagingOperatorTradeName",
                table: "Product",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FBOBottlerAddress",
                table: "Product",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FBOBottlerName",
                table: "Product",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FBOBottlingCountry",
                table: "Product",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FBOBottlingPlace",
                table: "Product",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FBOCode",
                table: "Product",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PackagingOperatorTradeName",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "FBOBottlerAddress",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "FBOBottlerName",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "FBOBottlingCountry",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "FBOBottlingPlace",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "FBOCode",
                table: "Product");

            migrationBuilder.RenameColumn(
                name: "AdditionalInformation",
                table: "Product",
                newName: "FBOAdditionalInfo");

            migrationBuilder.AlterColumn<string>(
                name: "FBOAddress",
                table: "Product",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);
        }
    }
}
