using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class OrderItemMap : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItem");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.OrderId)
            .IsRequired()
            .HasColumnName("order_id");

        builder.Property(x => x.RecipeId)
            .IsRequired()
            .HasColumnName("recipe_id");

        builder.Property(x => x.Quantity)
            .IsRequired()
            .HasColumnName("quantity")
            .HasDefaultValue(1);

        builder.Property(x => x.UnitPrice)
            .IsRequired()
            .HasColumnName("unit_price")
            .HasColumnType("DECIMAL(18,2)");

        builder.Property(x => x.UnitCost)
            .IsRequired()
            .HasColumnName("unit_cost")
            .HasColumnType("DECIMAL(18,2)");

        builder
            .HasOne(x => x.Order)
            .WithMany(o => o.OrderItems)
            .HasForeignKey(x => x.OrderId)
            .HasConstraintName("fk_order_item_order")
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne(x => x.Recipe)
            .WithMany()
            .HasForeignKey(x => x.RecipeId)
            .HasConstraintName("fk_order_item_recipe")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
