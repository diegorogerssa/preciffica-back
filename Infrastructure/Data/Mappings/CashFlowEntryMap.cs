using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class CashFlowEntryMap : IEntityTypeConfiguration<CashFlowEntry>
{
    public void Configure(EntityTypeBuilder<CashFlowEntry> builder)
    {
        builder.ToTable("CashFlowEntry");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.OwnerId)
            .IsRequired()
            .HasColumnName("owner_id");

        builder.Property(x => x.Date)
            .IsRequired()
            .HasColumnName("date")
            .HasColumnType("TIMESTAMP");

        builder.Property(x => x.Description)
            .IsRequired()
            .HasColumnName("description")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);

        builder.Property(x => x.Type)
            .IsRequired()
            .HasColumnName("type")
            .HasColumnType("VARCHAR")
            .HasMaxLength(20);

        builder.Property(x => x.Amount)
            .IsRequired()
            .HasColumnName("amount")
            .HasColumnType("DECIMAL(18,2)");

        builder.Property(x => x.Category)
            .HasColumnName("category")
            .HasColumnType("VARCHAR")
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(x => x.OrderId)
            .HasColumnName("order_id")
            .IsRequired(false);

        builder.Property(x => x.Source)
            .IsRequired()
            .HasColumnName("source")
            .HasColumnType("VARCHAR")
            .HasMaxLength(30)
            .HasDefaultValue("Manual");

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("TIMESTAMP");

        builder.HasIndex(x => new { x.OwnerId, x.Date });
        builder.HasIndex(x => x.OrderId);

        builder
            .HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .HasConstraintName("fk_cash_flow_entry_owner")
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne(x => x.Order)
            .WithMany()
            .HasForeignKey(x => x.OrderId)
            .HasConstraintName("fk_cash_flow_entry_order")
            .OnDelete(DeleteBehavior.SetNull);
    }
}
