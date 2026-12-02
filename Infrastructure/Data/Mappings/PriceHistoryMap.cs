using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class PriceHistoryMap : IEntityTypeConfiguration<PriceHistory>
{
    public void Configure(EntityTypeBuilder<PriceHistory> builder)
    {
        builder.ToTable("PriceHistory");
        
        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();
        
        builder.Property(x => x.ProductId)
            .IsRequired()
            .HasColumnName("product_id");
        
        builder.Property(x => x.Price)
            .IsRequired()
            .HasColumnName("price")
            .HasColumnType("decimal(18,2)");
        
        builder.Property(x => x.PurchaseDate)
            .IsRequired()
            .HasColumnName("purchase_date")
            .HasColumnType("TIMESTAMP");
        
        builder.Property(x => x.Supplier)
            .IsRequired()
            .HasColumnName("supplier")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);
        
        builder
            .HasOne(x => x.Product)
            .WithMany(x => x.PriceHistories)
            .HasForeignKey(x => x.ProductId)
            .HasConstraintName("fk_price_history_product")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
