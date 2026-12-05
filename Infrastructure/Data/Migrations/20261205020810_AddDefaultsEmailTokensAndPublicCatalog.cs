using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDefaultsEmailTokensAndPublicCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "show_in_catalog",
                table: "Recipe",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "default_card_fee_percentage",
                table: "GlobalSettings",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 2m);

            migrationBuilder.AddColumn<decimal>(
                name: "default_platform_fee_percentage",
                table: "GlobalSettings",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 12m);

            migrationBuilder.AddColumn<decimal>(
                name: "default_yield",
                table: "GlobalSettings",
                type: "decimal(10,2)",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<bool>(
                name: "catalog_enabled",
                table: "Account",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "email_verified",
                table: "Account",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "email_verified_at",
                table: "Account",
                type: "TIMESTAMP",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_bio",
                table: "Account",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_name",
                table: "Account",
                type: "VARCHAR",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "store_whatsapp",
                table: "Account",
                type: "VARCHAR",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AccountToken",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    account_id = table.Column<int>(type: "INTEGER", nullable: false),
                    type = table.Column<string>(type: "VARCHAR", maxLength: 50, nullable: false),
                    token_hash = table.Column<string>(type: "VARCHAR", maxLength: 128, nullable: false),
                    expires_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    used_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: true),
                    created_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountToken", x => x.Id);
                    table.ForeignKey(
                        name: "fk_account_token_account",
                        column: x => x.account_id,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountToken_account_id_type",
                table: "AccountToken",
                columns: new[] { "account_id", "type" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountToken_token_hash",
                table: "AccountToken",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountToken");

            migrationBuilder.DropColumn(
                name: "show_in_catalog",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "default_card_fee_percentage",
                table: "GlobalSettings");

            migrationBuilder.DropColumn(
                name: "default_platform_fee_percentage",
                table: "GlobalSettings");

            migrationBuilder.DropColumn(
                name: "default_yield",
                table: "GlobalSettings");

            migrationBuilder.DropColumn(
                name: "catalog_enabled",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "email_verified",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "email_verified_at",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_bio",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_name",
                table: "Account");

            migrationBuilder.DropColumn(
                name: "store_whatsapp",
                table: "Account");
        }
    }
}
