using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRecipePriceHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RecipePriceHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    recipe_id = table.Column<int>(type: "INTEGER", nullable: false),
                    cost = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    suggested_price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    suggested_platform_price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    recorded_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    reason = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipePriceHistory", x => x.Id);
                    table.ForeignKey(
                        name: "fk_recipe_price_history_recipe",
                        column: x => x.recipe_id,
                        principalTable: "Recipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecipePriceHistory_recipe_id",
                table: "RecipePriceHistory",
                column: "recipe_id");

            // Preencher registro inicial para receitas já existentes sem histórico
            migrationBuilder.Sql(@"
                INSERT INTO RecipePriceHistory (recipe_id, cost, suggested_price, suggested_platform_price, recorded_at, reason)
                SELECT r.Id, r.cost, r.suggested_price, r.suggested_platform_price, CURRENT_TIMESTAMP, 'Registro inicial'
                FROM Recipe r
                WHERE NOT EXISTS (
                    SELECT 1 FROM RecipePriceHistory rph WHERE rph.recipe_id = r.Id
                );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecipePriceHistory");
        }
    }
}
