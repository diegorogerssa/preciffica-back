using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPrecificaChefeEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "card_fee_percentage",
                table: "Recipe",
                type: "numeric(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "final_price",
                table: "Recipe",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "fixed_costs_percentage",
                table: "Recipe",
                type: "numeric(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "platform_fee_percentage",
                table: "Recipe",
                type: "numeric(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "suggested_price",
                table: "Recipe",
                type: "numeric(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "variable_costs_percentage",
                table: "Recipe",
                type: "numeric(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CardFee",
                table: "Order",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CompanyProfit",
                table: "Order",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "NetProfit",
                table: "Order",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PlatformFeeAmount",
                table: "Order",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SalaryProfit",
                table: "Order",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "SaleType",
                table: "Order",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "GlobalSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    company_profit_percentage = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    salary_profit_percentage = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    last_updated = table.Column<DateTime>(type: "TIMESTAMP", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GlobalSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PriceHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_id = table.Column<int>(type: "integer", nullable: false),
                    price = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    purchase_date = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    supplier = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceHistory", x => x.Id);
                    table.ForeignKey(
                        name: "fk_price_history_product",
                        column: x => x.product_id,
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PriceHistory_product_id",
                table: "PriceHistory",
                column: "product_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GlobalSettings");

            migrationBuilder.DropTable(
                name: "PriceHistory");

            migrationBuilder.DropColumn(
                name: "card_fee_percentage",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "final_price",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "fixed_costs_percentage",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "platform_fee_percentage",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "suggested_price",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "variable_costs_percentage",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "CardFee",
                table: "Order");

            migrationBuilder.DropColumn(
                name: "CompanyProfit",
                table: "Order");

            migrationBuilder.DropColumn(
                name: "NetProfit",
                table: "Order");

            migrationBuilder.DropColumn(
                name: "PlatformFeeAmount",
                table: "Order");

            migrationBuilder.DropColumn(
                name: "SalaryProfit",
                table: "Order");

            migrationBuilder.DropColumn(
                name: "SaleType",
                table: "Order");
        }
    }
}
