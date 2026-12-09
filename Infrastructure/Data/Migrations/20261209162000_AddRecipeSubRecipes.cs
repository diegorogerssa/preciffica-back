using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRecipeSubRecipes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_sub_recipe",
                table: "Recipe",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "RecipeSubRecipe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    parent_recipe_id = table.Column<int>(type: "INTEGER", nullable: false),
                    sub_recipe_id = table.Column<int>(type: "INTEGER", nullable: false),
                    factor = table.Column<decimal>(type: "DECIMAL(10,4)", nullable: false, defaultValue: 1m),
                    sort_order = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeSubRecipe", x => x.Id);
                    table.ForeignKey(
                        name: "fk_recipe_sub_recipe_child",
                        column: x => x.sub_recipe_id,
                        principalTable: "Recipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recipe_sub_recipe_parent",
                        column: x => x.parent_recipe_id,
                        principalTable: "Recipe",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecipeSubRecipe_parent_recipe_id_sub_recipe_id",
                table: "RecipeSubRecipe",
                columns: new[] { "parent_recipe_id", "sub_recipe_id" });

            migrationBuilder.CreateIndex(
                name: "IX_RecipeSubRecipe_sub_recipe_id",
                table: "RecipeSubRecipe",
                column: "sub_recipe_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecipeSubRecipe");

            migrationBuilder.DropColumn(
                name: "is_sub_recipe",
                table: "Recipe");
        }
    }
}
