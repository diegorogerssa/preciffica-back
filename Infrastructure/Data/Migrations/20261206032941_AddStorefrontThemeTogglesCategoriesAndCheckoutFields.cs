using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStorefrontThemeTogglesCategoriesAndCheckoutFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "show_banner",
                table: "Account",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "show_featured_section",
                table: "Account",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "store_checkout_fields_json",
                table: "Account",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_theme",
                table: "Account",
                type: "VARCHAR",
                maxLength: 40,
                nullable: false,
                defaultValue: "sweet-gold");

            migrationBuilder.CreateTable(
                name: "StoreCategory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    owner_id = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "VARCHAR", maxLength: 60, nullable: false),
                    image_url = table.Column<string>(type: "VARCHAR", maxLength: 1024, nullable: true),
                    image_public_id = table.Column<string>(type: "VARCHAR", maxLength: 512, nullable: true),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoreCategory", x => x.Id);
                    table.ForeignKey(
                        name: "fk_store_category_owner",
                        column: x => x.owner_id,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StoreCategory_owner_id_sort_order",
                table: "StoreCategory",
                columns: new[] { "owner_id", "sort_order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StoreCategory");

            migrationBuilder.DropColumn(
                name: "show_banner",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "show_featured_section",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_checkout_fields_json",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_theme",
                table: "Account");
        }
    }
}
