using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogCategoriesGalleryAndStoreBranding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "category",
                table: "Recipe",
                type: "VARCHAR",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_featured",
                table: "Recipe",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "store_banner_image_public_id",
                table: "Account",
                type: "VARCHAR",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_banner_image_url",
                table: "Account",
                type: "VARCHAR",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_banner_subtitle",
                table: "Account",
                type: "VARCHAR",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_banner_title",
                table: "Account",
                type: "VARCHAR",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_logo_public_id",
                table: "Account",
                type: "VARCHAR",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_logo_url",
                table: "Account",
                type: "VARCHAR",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_promo_subtitle",
                table: "Account",
                type: "VARCHAR",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_promo_title",
                table: "Account",
                type: "VARCHAR",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecipeImage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    recipe_id = table.Column<int>(type: "INTEGER", nullable: false),
                    url = table.Column<string>(type: "VARCHAR", maxLength: 1024, nullable: false),
                    public_id = table.Column<string>(type: "VARCHAR", maxLength: 512, nullable: false),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeImage", x => x.Id);
                    table.ForeignKey(
                        name: "fk_recipe_image_recipe",
                        column: x => x.recipe_id,
                        principalTable: "Recipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecipeImage_recipe_id_sort_order",
                table: "RecipeImage",
                columns: new[] { "recipe_id", "sort_order" });

            migrationBuilder.Sql("""
                INSERT INTO "RecipeImage" ("recipe_id", "url", "public_id", "sort_order", "created_at")
                SELECT "Id", "ImageUrl", COALESCE("image_public_id", ''), 0, CURRENT_TIMESTAMP
                FROM "Recipe"
                WHERE "ImageUrl" IS NOT NULL AND TRIM("ImageUrl") != '';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecipeImage");

            migrationBuilder.DropColumn(
                name: "category",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "is_featured",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "store_banner_image_public_id",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_banner_image_url",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_banner_subtitle",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_banner_title",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_logo_public_id",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_logo_url",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_promo_subtitle",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_promo_title",
                table: "Account");
        }
    }
}
