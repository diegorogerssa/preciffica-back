using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryIconKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "icon_key",
                table: "StoreCategory",
                type: "VARCHAR",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_all_category_icon_key",
                table: "Account",
                type: "VARCHAR",
                maxLength: 60,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "icon_key",
                table: "StoreCategory");

            migrationBuilder.DropColumn(
                name: "store_all_category_icon_key",
                table: "Account");
        }
    }
}
