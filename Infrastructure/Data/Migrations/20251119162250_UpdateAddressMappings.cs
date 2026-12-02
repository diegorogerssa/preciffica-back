using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAddressMappings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "zip_code",
                table: "User");

            migrationBuilder.AddColumn<string>(
                name: "zip_code",
                table: "Address",
                type: "VARCHAR",
                maxLength: 15,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "zip_code",
                table: "Address");

            migrationBuilder.AddColumn<string>(
                name: "zip_code",
                table: "User",
                type: "VARCHAR",
                maxLength: 8,
                nullable: false,
                defaultValue: "");
        }
    }
}
