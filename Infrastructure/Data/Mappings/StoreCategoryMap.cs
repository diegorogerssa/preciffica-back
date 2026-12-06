using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class StoreCategoryMap : IEntityTypeConfiguration<StoreCategory>
{
    public void Configure(EntityTypeBuilder<StoreCategory> builder)
    {
        builder.ToTable("StoreCategory");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.OwnerId)
            .IsRequired()
            .HasColumnName("owner_id");

        builder.Property(x => x.Name)
            .IsRequired()
            .HasColumnName("name")
            .HasColumnType("VARCHAR")
            .HasMaxLength(60);

        builder.Property(x => x.IconKey)
            .HasColumnName("icon_key")
            .HasColumnType("VARCHAR")
            .HasMaxLength(60)
            .IsRequired(false);

        builder.Property(x => x.ImageUrl)
            .HasColumnName("image_url")
            .HasColumnType("VARCHAR")
            .HasMaxLength(1024)
            .IsRequired(false);

        builder.Property(x => x.ImagePublicId)
            .HasColumnName("image_public_id")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(x => x.SortOrder)
            .IsRequired()
            .HasColumnName("sort_order")
            .HasDefaultValue(0);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("TIMESTAMP");

        builder.HasIndex(x => new { x.OwnerId, x.SortOrder });

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .HasConstraintName("fk_store_category_owner")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
