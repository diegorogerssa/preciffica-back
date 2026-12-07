using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class ProductMap : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Product");
        
        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.OwnerId)
            .IsRequired()
            .HasColumnName("owner_id");

        builder.HasIndex(x => x.OwnerId);

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .HasConstraintName("fk_product_owner")
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.Property(x => x.Name)
            .IsRequired()
            .HasColumnName("name")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);

        builder.Property(x => x.PackageQuantity)
            .IsRequired()
            .HasColumnName("package_quantity")
            .HasColumnType("INT");
        
        builder.Property(x => x.Price)
            .IsRequired()
            .HasColumnName("price")
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.Supplier)
            .HasColumnName("supplier")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);

        builder.Property(x => x.Unit)
            .IsRequired()
            .HasColumnName("unit")
            .HasColumnType("VARCHAR")
            .HasMaxLength(10)
            .HasDefaultValue("g");

        builder.Property(x => x.UnitWeightGrams)
            .HasColumnName("unit_weight_grams")
            .HasColumnType("DECIMAL(10,2)")
            .IsRequired(false);
        
        builder
            .HasMany(x => x.PricesProducts)
            .WithOne(x => x.Product)
            .HasForeignKey(x => x.ProductId)
            .HasConstraintName("fk_product_price")
            .OnDelete(DeleteBehavior.Cascade);
        
        builder
            .HasMany(x => x.RecipeProducts)
            .WithOne(x => x.Product)
            .HasForeignKey(x => x.ProductId)
            .HasConstraintName("fk_recipe_product_product")
            .OnDelete(DeleteBehavior.Cascade);
    }
}