using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCashFlowEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CashFlowEntry",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    owner_id = table.Column<int>(type: "INTEGER", nullable: false),
                    date = table.Column<DateTime>(type: "TIMESTAMP", nullable: false),
                    description = table.Column<string>(type: "VARCHAR", maxLength: 255, nullable: false),
                    type = table.Column<string>(type: "VARCHAR", maxLength: 20, nullable: false),
                    amount = table.Column<decimal>(type: "DECIMAL(18,2)", nullable: false),
                    category = table.Column<string>(type: "VARCHAR", maxLength: 100, nullable: true),
                    order_id = table.Column<int>(type: "INTEGER", nullable: true),
                    source = table.Column<string>(type: "VARCHAR", maxLength: 30, nullable: false, defaultValue: "Manual"),
                    created_at = table.Column<DateTime>(type: "TIMESTAMP", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashFlowEntry", x => x.Id);
                    table.ForeignKey(
                        name: "fk_cash_flow_entry_order",
                        column: x => x.order_id,
                        principalTable: "Order",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_cash_flow_entry_owner",
                        column: x => x.owner_id,
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CashFlowEntry_order_id",
                table: "CashFlowEntry",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_CashFlowEntry_owner_id_date",
                table: "CashFlowEntry",
                columns: new[] { "owner_id", "date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CashFlowEntry");
        }
    }
}
