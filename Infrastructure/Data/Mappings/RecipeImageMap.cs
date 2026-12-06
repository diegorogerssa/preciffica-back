using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class RecipeImageMap : IEntityTypeConfiguration<RecipeImage>
{
    public void Configure(EntityTypeBuilder<RecipeImage> builder)
    {
        builder.ToTable("RecipeImage");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.RecipeId)
            .IsRequired()
            .HasColumnName("recipe_id");

        builder.Property(x => x.Url)
            .IsRequired()
            .HasColumnName("url")
            .HasColumnType("VARCHAR")
            .HasMaxLength(1024);

        builder.Property(x => x.PublicId)
            .IsRequired()
            .HasColumnName("public_id")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512);

        builder.Property(x => x.SortOrder)
            .IsRequired()
            .HasColumnName("sort_order")
            .HasDefaultValue(0);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("TIMESTAMP");

        builder.HasIndex(x => new { x.RecipeId, x.SortOrder });
    }
}
