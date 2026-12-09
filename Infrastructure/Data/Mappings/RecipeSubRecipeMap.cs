using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class RecipeSubRecipeMap : IEntityTypeConfiguration<RecipeSubRecipe>
{
    public void Configure(EntityTypeBuilder<RecipeSubRecipe> builder)
    {
        builder.ToTable("RecipeSubRecipe");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ParentRecipeId)
            .IsRequired()
            .HasColumnName("parent_recipe_id");

        builder.Property(x => x.SubRecipeId)
            .IsRequired()
            .HasColumnName("sub_recipe_id");

        builder.Property(x => x.Factor)
            .IsRequired()
            .HasColumnName("factor")
            .HasColumnType("DECIMAL(10,4)")
            .HasDefaultValue(1m);

        builder.Property(x => x.SortOrder)
            .IsRequired()
            .HasColumnName("sort_order")
            .HasDefaultValue(0);

        builder.HasIndex(x => new { x.ParentRecipeId, x.SubRecipeId });

        builder
            .HasOne(x => x.ParentRecipe)
            .WithMany(r => r.SubRecipes)
            .HasForeignKey(x => x.ParentRecipeId)
            .HasConstraintName("fk_recipe_sub_recipe_parent")
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne(x => x.SubRecipe)
            .WithMany(r => r.UsedInRecipes)
            .HasForeignKey(x => x.SubRecipeId)
            .HasConstraintName("fk_recipe_sub_recipe_child")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
