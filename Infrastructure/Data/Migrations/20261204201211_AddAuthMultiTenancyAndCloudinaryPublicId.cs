using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthMultiTenancyAndCloudinaryPublicId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "owner_id",
                table: "User",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "image_public_id",
                table: "Recipe",
                type: "VARCHAR",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "owner_id",
                table: "Recipe",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "owner_id",
                table: "Product",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "owner_id",
                table: "Order",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "owner_id",
                table: "GlobalSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Account",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    username = table.Column<string>(type: "VARCHAR", maxLength: 50, nullable: false),
                    email = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: false),
                    password_hash = table.Column<string>(type: "VARCHAR", maxLength: 512, nullable: true),
                    display_name = table.Column<string>(type: "VARCHAR", maxLength: 150, nullable: true),
                    avatar_url = table.Column<string>(type: "VARCHAR", maxLength: 512, nullable: true),
                    is_active = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Account", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExternalLogin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    account_id = table.Column<int>(type: "INTEGER", nullable: false),
                    provider = table.Column<string>(type: "VARCHAR", maxLength: 50, nullable: false),
                    provider_key = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: false),
                    provider_email = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: true),
                    created_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExternalLogin", x => x.Id);
                    table.ForeignKey(
                        name: "fk_external_login_account",
                        column: x => x.account_id,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefreshToken",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    account_id = table.Column<int>(type: "INTEGER", nullable: false),
                    token_hash = table.Column<string>(type: "VARCHAR", maxLength: 128, nullable: false),
                    expires_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    created_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    revoked_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: true),
                    replaced_by_token_hash = table.Column<string>(type: "VARCHAR", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshToken", x => x.Id);
                    table.ForeignKey(
                        name: "fk_refresh_token_account",
                        column: x => x.account_id,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_User_owner_id",
                table: "User",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_Recipe_owner_id",
                table: "Recipe",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_Product_owner_id",
                table: "Product",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_Order_owner_id",
                table: "Order",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_GlobalSettings_owner_id",
                table: "GlobalSettings",
                column: "owner_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Account_email",
                table: "Account",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Account_username",
                table: "Account",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExternalLogin_account_id",
                table: "ExternalLogin",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "IX_ExternalLogin_provider_provider_key",
                table: "ExternalLogin",
                columns: new[] { "provider", "provider_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_account_id",
                table: "RefreshToken",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_token_hash",
                table: "RefreshToken",
                column: "token_hash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_global_settings_owner",
                table: "GlobalSettings",
                column: "owner_id",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_order_owner",
                table: "Order",
                column: "owner_id",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_product_owner",
                table: "Product",
                column: "owner_id",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_recipe_owner",
                table: "Recipe",
                column: "owner_id",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_user_owner",
                table: "User",
                column: "owner_id",
                principalTable: "Account",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_global_settings_owner",
                table: "GlobalSettings");

            migrationBuilder.DropForeignKey(
                name: "fk_order_owner",
                table: "Order");

            migrationBuilder.DropForeignKey(
                name: "fk_product_owner",
                table: "Product");

            migrationBuilder.DropForeignKey(
                name: "fk_recipe_owner",
                table: "Recipe");

            migrationBuilder.DropForeignKey(
                name: "fk_user_owner",
                table: "User");

            migrationBuilder.DropTable(
                name: "ExternalLogin");

            migrationBuilder.DropTable(
                name: "RefreshToken");

            migrationBuilder.DropTable(
                name: "Account");

            migrationBuilder.DropIndex(
                name: "IX_User_owner_id",
                table: "User");

            migrationBuilder.DropIndex(
                name: "IX_Recipe_owner_id",
                table: "Recipe");

            migrationBuilder.DropIndex(
                name: "IX_Product_owner_id",
                table: "Product");

            migrationBuilder.DropIndex(
                name: "IX_Order_owner_id",
                table: "Order");

            migrationBuilder.DropIndex(
                name: "IX_GlobalSettings_owner_id",
                table: "GlobalSettings");

            migrationBuilder.DropColumn(
                name: "owner_id",
                table: "User");

            migrationBuilder.DropColumn(
                name: "image_public_id",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "owner_id",
                table: "Recipe");

            migrationBuilder.DropColumn(
                name: "owner_id",
                table: "Product");

            migrationBuilder.DropColumn(
                name: "owner_id",
                table: "Order");

            migrationBuilder.DropColumn(
                name: "owner_id",
                table: "GlobalSettings");
        }
    }
}
