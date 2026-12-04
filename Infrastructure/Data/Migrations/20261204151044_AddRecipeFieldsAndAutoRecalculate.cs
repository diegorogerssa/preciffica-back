using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRecipeFieldsAndAutoRecalculate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "Recipe",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "final_weight",
                table: "Recipe",
                type: "DECIMAL(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "suggested_platform_price",
                table: "Recipe",
                type: "DECIMAL(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "auto_recalculate_recipe_cost",
                table: "GlobalSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "description",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "final_weight",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "suggested_platform_price",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "auto_recalculate_recipe_cost",
                table: "GlobalSettings");
        }
    }
}
