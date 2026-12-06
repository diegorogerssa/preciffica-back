using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStorefrontAdvancedCustomization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "show_best_seller_badge",
                table: "Account",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "show_weight_and_yield",
                table: "Account",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "store_all_category_image_public_id",
                table: "Account",
                type: "VARCHAR",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_all_category_image_url",
                table: "Account",
                type: "VARCHAR",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_announcement_bar",
                table: "Account",
                type: "VARCHAR",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_banner_mode",
                table: "Account",
                type: "VARCHAR",
                maxLength: 30,
                nullable: false,
                defaultValue: "custom");

            migrationBuilder.AddColumn<int>(
                name: "store_banner_recipe_id",
                table: "Account",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_custom_colors_json",
                table: "Account",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_whatsapp_greeting",
                table: "Account",
                type: "VARCHAR",
                maxLength: 240,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "show_best_seller_badge",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "show_weight_and_yield",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_all_category_image_public_id",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_all_category_image_url",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_announcement_bar",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_banner_mode",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_banner_recipe_id",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_custom_colors_json",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_whatsapp_greeting",
                table: "Account");
        }
    }
}
