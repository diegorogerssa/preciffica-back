using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPostImportImprovementsAndOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "unit_weight_grams",
                table: "Product",
                type: "DECIMAL(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "onboarding_completed",
                table: "Account",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            // Converter insumos legados em 'kg' -> 'g' e 'l' -> 'ml' preservando custos e pesos
            migrationBuilder.Sql(@"
                UPDATE RecipeProduct
                SET quantity = quantity * 1000
                WHERE ProductId IN (
                    SELECT Id FROM Product WHERE LOWER(unit) IN ('kg', 'l')
                );

                UPDATE Product
                SET package_quantity = package_quantity * 1000,
                    unit = CASE LOWER(unit) WHEN 'kg' THEN 'g' WHEN 'l' THEN 'ml' ELSE unit END
                WHERE LOWER(unit) IN ('kg', 'l');
            ");

            // Preencher histórico inicial de preço para insumos importados/antigos que ainda não possuem registro
            migrationBuilder.Sql(@"
                INSERT INTO PriceHistory (product_id, price, purchase_date, supplier)
                SELECT p.Id, p.price, CURRENT_TIMESTAMP, COALESCE(NULLIF(TRIM(p.supplier), ''), 'Cadastro inicial')
                FROM Product p
                WHERE NOT EXISTS (
                    SELECT 1 FROM PriceHistory ph WHERE ph.product_id = p.Id
                );
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "unit_weight_grams",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "onboarding_completed",
                table: "Account");
        }
    }
}
