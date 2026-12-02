using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class HistoricalProductPriceMap : IEntityTypeConfiguration<HistoricalProductPrice>
{
    public void Configure(EntityTypeBuilder<HistoricalProductPrice> builder)
    {
        builder.ToTable("HistoricalProductPrice");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.price)
            .IsRequired()
            .HasColumnName("price")
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.dateRecorded)
            .IsRequired()
            .HasColumnName("date_recorded")
            .HasColumnType("TIMESTAMP");
        
        // mapeia a FK
        builder.Property(x => x.ProductId)
            .IsRequired()
            .HasColumnName("product_id");

        // define o relacionamento com Product
        builder.HasOne(x => x.Product)
            .WithMany(p => p.PricesProducts)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}