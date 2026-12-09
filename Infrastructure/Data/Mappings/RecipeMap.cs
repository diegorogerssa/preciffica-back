using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class RecipeMap : IEntityTypeConfiguration<Recipe>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.ToTable("Recipe");
        
        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.OwnerId)
            .IsRequired()
            .HasColumnName("owner_id");

        builder.Property(x => x.ImagePublicId)
            .HasColumnName("image_public_id")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(x => x.Category)
            .HasColumnName("category")
            .HasColumnType("VARCHAR")
            .HasMaxLength(60)
            .IsRequired(false);

        builder.Property(x => x.IsFeatured)
            .IsRequired()
            .HasColumnName("is_featured")
            .HasDefaultValue(false);

        builder.Property(x => x.ShowInCatalog)
            .IsRequired()
            .HasColumnName("show_in_catalog")
            .HasDefaultValue(true);

        builder.Property(x => x.IsSubRecipe)
            .IsRequired()
            .HasColumnName("is_sub_recipe")
            .HasDefaultValue(false);

        builder.HasIndex(x => x.OwnerId);

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .HasConstraintName("fk_recipe_owner")
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.Property(x => x.Name)
            .IsRequired()
            .HasColumnName("name")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);
        
        builder.Property(x => x.Cost)
            .IsRequired()
            .HasColumnName("cost")
            .HasColumnType("DECIMAL(18,2)");

        builder.Property(x => x.FinalWeight)
            .HasColumnName("final_weight")
            .HasColumnType("DECIMAL(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType("TEXT")
            .IsRequired(false);
        
        builder.Property(x => x.FixedCostsPercentage)
            .HasColumnName("fixed_costs_percentage")
            .HasColumnType("DECIMAL(5,2)")
            .HasDefaultValue(0);
        
        builder.Property(x => x.VariableCostsPercentage)
            .HasColumnName("variable_costs_percentage")
            .HasColumnType("DECIMAL(5,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.ProfitPercentage)
            .HasColumnName("profit_percentage")
            .HasColumnType("DECIMAL(6,2)")
            .HasDefaultValue(100m);

        builder.Property(x => x.Yield)
            .HasColumnName("yield")
            .HasColumnType("DECIMAL(10,2)")
            .HasDefaultValue(1m);
        
        builder.Property(x => x.CardFeePercentage)
            .HasColumnName("card_fee_percentage")
            .HasColumnType("DECIMAL(5,2)")
            .HasDefaultValue(0);
        
        builder.Property(x => x.PlatformFeePercentage)
            .HasColumnName("platform_fee_percentage")
            .HasColumnType("DECIMAL(5,2)")
            .HasDefaultValue(0);
        
        builder.Property(x => x.SuggestedPrice)
            .HasColumnName("suggested_price")
            .HasColumnType("DECIMAL(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.SuggestedPlatformPrice)
            .HasColumnName("suggested_platform_price")
            .HasColumnType("DECIMAL(18,2)")
            .HasDefaultValue(0);
        
        builder.Property(x => x.FinalPrice)
            .HasColumnName("final_price")
            .HasColumnType("DECIMAL(18,2)")
            .HasDefaultValue(0);
        
        builder
            .HasMany(x => x.RecipeProducts)
            .WithOne(x => x.Recipe)
            .HasForeignKey(x => x.RecipeId)
            .HasConstraintName("fk_recipe_product_recipe")
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasMany(x => x.Images)
            .WithOne(x => x.Recipe)
            .HasForeignKey(x => x.RecipeId)
            .HasConstraintName("fk_recipe_image_recipe")
            .OnDelete(DeleteBehavior.Cascade);
    }
}