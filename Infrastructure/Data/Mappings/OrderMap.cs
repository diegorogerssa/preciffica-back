using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;
public class OrderMap : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Order");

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
            .HasConstraintName("fk_order_owner")
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.PlatformId)
            .IsRequired()
            .HasColumnName("platform_id")
            .HasColumnType("INT");

        builder.Property(x => x.DateOrder)
            .IsRequired()
            .HasColumnName("date_order")
            .HasColumnType("TIMESTAMP");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasColumnName("status")
            .HasColumnType("INT")
            .HasConversion<int>();

        builder.Property(x => x.RecipeId)
            .IsRequired()
            .HasColumnName("recipe_id");

        builder.Property(x => x.UserId)
            .IsRequired()
            .HasColumnName("user_id");

        builder.Property(x => x.DeliveryFee)
            .HasColumnName("delivery_fee")
            .HasColumnType("DECIMAL(18,2)")
            .HasDefaultValue(0);

        builder.Property(x => x.TotalValue)
            .HasColumnName("total_value")
            .HasColumnType("DECIMAL(18,2)")
            .HasDefaultValue(0);
        
        builder
            .HasOne(x => x.Recipe)
            .WithMany()
            .HasForeignKey(x => x.RecipeId)
            .HasConstraintName("fk_order_recipe")
            .OnDelete(DeleteBehavior.Restrict);
        
        builder
            .HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_order_user")
            .OnDelete(DeleteBehavior.Restrict);
        
        builder
            .HasOne(x => x.PlatformFee)
            .WithMany()
            .HasForeignKey(x => x.PlatformId)
            .HasConstraintName("fk_order_platform")
            .OnDelete(DeleteBehavior.Restrict);
        
        builder
            .HasOne(x => x.Price)
            .WithOne(p => p.Order)
            .HasForeignKey<Price>(p => p.OrderId)
            .HasConstraintName("fk_price_order")
            .OnDelete(DeleteBehavior.Cascade);
    }
}