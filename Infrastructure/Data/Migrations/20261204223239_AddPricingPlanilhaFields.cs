using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPricingPlanilhaFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "profit_percentage",
                table: "Recipe",
                type: "DECIMAL(6,2)",
                nullable: false,
                defaultValue: 100m);

            migrationBuilder.AddColumn<decimal>(
                name: "yield",
                table: "Recipe",
                type: "DECIMAL(10,2)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "default_profit_percentage",
                table: "GlobalSettings",
                type: "decimal(6,2)",
                nullable: false,
                defaultValue: 100m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "profit_percentage",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "yield",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "default_profit_percentage",
                table: "GlobalSettings");
        }
    }
}
