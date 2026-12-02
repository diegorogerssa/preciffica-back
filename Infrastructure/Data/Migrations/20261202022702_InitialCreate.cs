using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GlobalSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    company_profit_percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    salary_profit_percentage = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    last_updated = table.Column<DateTime>(type: "TIMESTAMP", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GlobalSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlatformFee",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<int>(type: "VARCHAR", maxLength: 255, nullable: false),
                    percentage_rate = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatformFee", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Product",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: false),
                    package_quantity = table.Column<int>(type: "INT", nullable: false),
                    price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    supplier = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: true),
                    unit = table.Column<string>(type: "VARCHAR", maxLength: 10, nullable: false, defaultValue: "g")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Product", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Recipe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: false),
                    cost = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false),
                    fixed_costs_percentage = table.Column<decimal>(type: "DECIMAL(5,2)", nullable: false, defaultValue: 0m),
                    variable_costs_percentage = table.Column<decimal>(type: "DECIMAL(5,2)", nullable: false, defaultValue: 0m),
                    card_fee_percentage = table.Column<decimal>(type: "DECIMAL(5,2)", nullable: false, defaultValue: 0m),
                    platform_fee_percentage = table.Column<decimal>(type: "DECIMAL(5,2)", nullable: false, defaultValue: 0m),
                    suggested_price = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false, defaultValue: 0m),
                    final_price = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recipe", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "User",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: false),
                    is_admin = table.Column<bool>(type: "BOOLEAN", nullable: false),
                    nickname = table.Column<string>(type: "VARCHAR", maxLength: 50, nullable: true),
                    date_of_birth = table.Column<DateTime>(type: "TIMESTAMP", nullable: true),
                    password = table.Column<string>(type: "VARCHAR", maxLength: 128, nullable: false),
                    profile_image = table.Column<string>(type: "VARCHAR", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_User", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HistoricalProductPrice",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    date_recorded = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    product_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoricalProductPrice", x => x.Id);
                    table.ForeignKey(
                        name: "fk_product_price",
                        column: x => x.product_id,
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PriceHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    product_id = table.Column<int>(type: "INTEGER", nullable: false),
                    price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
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

            migrationBuilder.CreateTable(
                name: "RecipeProduct",
                columns: table => new
                {
                    RecipeId = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    quantity = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false),
                    unit_of_measure = table.Column<int>(type: "INT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeProduct", x => new { x.RecipeId, x.ProductId });
                    table.ForeignKey(
                        name: "fk_recipe_product_product",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_recipe_product_recipe",
                        column: x => x.RecipeId,
                        principalTable: "Recipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Address",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    street = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: false),
                    number = table.Column<int>(type: "INT", nullable: false),
                    district = table.Column<string>(type: "VARCHAR", maxLength: 100, nullable: false),
                    city = table.Column<string>(type: "VARCHAR", maxLength: 100, nullable: false),
                    phone = table.Column<string>(type: "VARCHAR", maxLength: 15, nullable: false),
                    zip_code = table.Column<string>(type: "VARCHAR", maxLength: 15, nullable: false),
                    user_id = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Address", x => x.Id);
                    table.ForeignKey(
                        name: "fk_address_user",
                        column: x => x.user_id,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Order",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    date_order = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    status = table.Column<int>(type: "INT", nullable: false),
                    recipe_id = table.Column<int>(type: "INTEGER", nullable: false),
                    user_id = table.Column<int>(type: "INTEGER", nullable: false),
                    platform_id = table.Column<int>(type: "INT", nullable: false),
                    SaleType = table.Column<int>(type: "INTEGER", nullable: false),
                    CardFee = table.Column<decimal>(type: "TEXT", nullable: false),
                    PlatformFeeAmount = table.Column<decimal>(type: "TEXT", nullable: false),
                    NetProfit = table.Column<decimal>(type: "TEXT", nullable: false),
                    CompanyProfit = table.Column<decimal>(type: "TEXT", nullable: false),
                    SalaryProfit = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Order", x => x.Id);
                    table.ForeignKey(
                        name: "fk_order_platform",
                        column: x => x.platform_id,
                        principalTable: "PlatformFee",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_recipe",
                        column: x => x.recipe_id,
                        principalTable: "Recipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_user",
                        column: x => x.user_id,
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Price",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    order_id = table.Column<int>(type: "INTEGER", nullable: false),
                    company_profit = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false),
                    profit_salary = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false),
                    tax_expenses = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false),
                    value_card_fee = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false),
                    value_platform_fee = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Price", x => x.Id);
                    table.ForeignKey(
                        name: "fk_price_order",
                        column: x => x.order_id,
                        principalTable: "Order",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Address_user_id",
                table: "Address",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HistoricalProductPrice_product_id",
                table: "HistoricalProductPrice",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_Order_platform_id",
                table: "Order",
                column: "platform_id");

            migrationBuilder.CreateIndex(
                name: "IX_Order_recipe_id",
                table: "Order",
                column: "recipe_id");

            migrationBuilder.CreateIndex(
                name: "IX_Order_user_id",
                table: "Order",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_Price_order_id",
                table: "Price",
                column: "order_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceHistory_product_id",
                table: "PriceHistory",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeProduct_ProductId",
                table: "RecipeProduct",
                column: "ProductId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Address");

            migrationBuilder.DropTable(
                name: "GlobalSettings");

            migrationBuilder.DropTable(
                name: "HistoricalProductPrice");

            migrationBuilder.DropTable(
                name: "Price");

            migrationBuilder.DropTable(
                name: "PriceHistory");

            migrationBuilder.DropTable(
                name: "RecipeProduct");

            migrationBuilder.DropTable(
                name: "Order");

            migrationBuilder.DropTable(
                name: "Product");

            migrationBuilder.DropTable(
                name: "PlatformFee");

            migrationBuilder.DropTable(
                name: "Recipe");

            migrationBuilder.DropTable(
                name: "User");
        }
    }
}
