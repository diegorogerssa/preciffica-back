using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class RecipeProductMap : IEntityTypeConfiguration<RecipeProduct>
{
    public void Configure(EntityTypeBuilder<RecipeProduct> builder)
    {
        builder.ToTable("RecipeProduct");
        
        builder.HasKey(rp => new { rp.RecipeId, rp.ProductId });
        
        builder
            .HasOne(rp => rp.Recipe)
            .WithMany(r => r.RecipeProducts)
            .HasForeignKey(rp => rp.RecipeId)
            .HasConstraintName("fk_recipe_product_recipe")
            .OnDelete(DeleteBehavior.Cascade);
        
        builder
            .HasOne(rp => rp.Product)
            .WithMany(p => p.RecipeProducts)
            .HasForeignKey(rp => rp.ProductId)
            .HasConstraintName("fk_recipe_product_product")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(rp => rp.Quantity)
            .IsRequired()
            .HasColumnName("quantity")
            .HasColumnType("DECIMAL(18,2)");

        builder.Property(rp => rp.UnitOfMeasure)
            .IsRequired()
            .HasColumnName("unit_of_measure")
            .HasColumnType("INT");
    }
}