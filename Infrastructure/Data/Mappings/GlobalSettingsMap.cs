using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class GlobalSettingsMap : IEntityTypeConfiguration<GlobalSettings>
{
    public void Configure(EntityTypeBuilder<GlobalSettings> builder)
    {
        builder.ToTable("GlobalSettings");
        
        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.OwnerId)
            .IsRequired()
            .HasColumnName("owner_id");

        builder.HasIndex(x => x.OwnerId).IsUnique();

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .HasConstraintName("fk_global_settings_owner")
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.Property(x => x.DefaultProfitPercentage)
            .IsRequired()
            .HasColumnName("default_profit_percentage")
            .HasColumnType("decimal(6,2)")
            .HasDefaultValue(100m);

        builder.Property(x => x.DefaultYield)
            .IsRequired()
            .HasColumnName("default_yield")
            .HasColumnType("decimal(10,2)")
            .HasDefaultValue(1m);

        builder.Property(x => x.DefaultCardFeePercentage)
            .IsRequired()
            .HasColumnName("default_card_fee_percentage")
            .HasColumnType("decimal(5,2)")
            .HasDefaultValue(2m);

        builder.Property(x => x.DefaultPlatformFeePercentage)
            .IsRequired()
            .HasColumnName("default_platform_fee_percentage")
            .HasColumnType("decimal(5,2)")
            .HasDefaultValue(12m);

        builder.Property(x => x.CompanyProfitPercentage)
            .IsRequired()
            .HasColumnName("company_profit_percentage")
            .HasColumnType("decimal(5,2)");
        
        builder.Property(x => x.SalaryProfitPercentage)
            .IsRequired()
            .HasColumnName("salary_profit_percentage")
            .HasColumnType("decimal(5,2)");

        builder.Property(x => x.AutoRecalculateRecipeCost)
            .IsRequired()
            .HasColumnName("auto_recalculate_recipe_cost")
            .HasDefaultValue(false);
        
        builder.Property(x => x.LastUpdated)
            .IsRequired()
            .HasColumnName("last_updated")
            .HasColumnType("TIMESTAMP");
    }
}
