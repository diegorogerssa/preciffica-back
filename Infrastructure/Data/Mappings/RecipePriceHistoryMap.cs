using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class RecipePriceHistoryMap : IEntityTypeConfiguration<RecipePriceHistory>
{
    public void Configure(EntityTypeBuilder<RecipePriceHistory> builder)
    {
        builder.ToTable("RecipePriceHistory");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.RecipeId)
            .IsRequired()
            .HasColumnName("recipe_id");

        builder.Property(x => x.Cost)
            .IsRequired()
            .HasColumnName("cost")
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.SuggestedPrice)
            .IsRequired()
            .HasColumnName("suggested_price")
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.SuggestedPlatformPrice)
            .IsRequired()
            .HasColumnName("suggested_platform_price")
            .HasColumnType("decimal(18,2)");

        builder.Property(x => x.RecordedAt)
            .IsRequired()
            .HasColumnName("recorded_at")
            .HasColumnType("TIMESTAMP");

        builder.Property(x => x.Reason)
            .IsRequired()
            .HasColumnName("reason")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);

        builder
            .HasOne(x => x.Recipe)
            .WithMany(x => x.PriceHistories)
            .HasForeignKey(x => x.RecipeId)
            .HasConstraintName("fk_recipe_price_history_recipe")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
