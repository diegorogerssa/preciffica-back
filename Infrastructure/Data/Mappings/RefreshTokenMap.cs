using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class RefreshTokenMap : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshToken");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.AccountId)
            .IsRequired()
            .HasColumnName("account_id");

        builder.Property(x => x.TokenHash)
            .IsRequired()
            .HasColumnName("token_hash")
            .HasColumnType("VARCHAR")
            .HasMaxLength(128);

        builder.Property(x => x.ExpiresAt)
            .IsRequired()
            .HasColumnName("expires_at")
            .HasColumnType("TIMESTAMP");

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("TIMESTAMP");

        builder.Property(x => x.RevokedAt)
            .HasColumnName("revoked_at")
            .HasColumnType("TIMESTAMP")
            .IsRequired(false);

        builder.Property(x => x.ReplacedByTokenHash)
            .HasColumnName("replaced_by_token_hash")
            .HasColumnType("VARCHAR")
            .HasMaxLength(128)
            .IsRequired(false);

        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.AccountId);

        builder.HasOne(x => x.Account)
            .WithMany(a => a.RefreshTokens)
            .HasForeignKey(x => x.AccountId)
            .HasConstraintName("fk_refresh_token_account")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
