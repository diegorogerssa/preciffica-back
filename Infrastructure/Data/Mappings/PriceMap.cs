using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class PriceMap : IEntityTypeConfiguration<Price>
{
    public void Configure(EntityTypeBuilder<Price> builder)
    {
        builder.ToTable("Price");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CompanyProfit)
            .IsRequired()
            .HasColumnName("company_profit")
            .HasColumnType("DECIMAL(18,2)");

        builder.Property(x => x.ProfitSalary)
            .IsRequired()
            .HasColumnName("profit_salary")
            .HasColumnType("DECIMAL(18,2)");

        builder.Property(x => x.TaxExpenses)
            .IsRequired()
            .HasColumnName("tax_expenses")
            .HasColumnType("DECIMAL(18,2)");

        builder.Property(x => x.ValueCardFee)
            .IsRequired()
            .HasColumnName("value_card_fee")
            .HasColumnType("DECIMAL(18,2)");

        builder.Property(x => x.ValuePlatformFeeId)
            .IsRequired()
            .HasColumnName("value_platform_fee")
            .HasColumnType("DECIMAL(18,2)");
    
        builder.Property(x => x.OrderId)
            .IsRequired()
            .HasColumnName("order_id");
        
        builder.HasIndex(x => x.OrderId)
            .IsUnique();
    }
}