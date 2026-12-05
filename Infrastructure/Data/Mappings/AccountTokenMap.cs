using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class AccountTokenMap : IEntityTypeConfiguration<AccountToken>
{
    public void Configure(EntityTypeBuilder<AccountToken> builder)
    {
        builder.ToTable("AccountToken");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.AccountId)
            .IsRequired()
            .HasColumnName("account_id");

        builder.Property(x => x.Type)
            .IsRequired()
            .HasColumnName("type")
            .HasColumnType("VARCHAR")
            .HasMaxLength(50);

        builder.Property(x => x.TokenHash)
            .IsRequired()
            .HasColumnName("token_hash")
            .HasColumnType("VARCHAR")
            .HasMaxLength(128);

        builder.Property(x => x.ExpiresAt)
            .IsRequired()
            .HasColumnName("expires_at")
            .HasColumnType("TIMESTAMP");

        builder.Property(x => x.UsedAt)
            .HasColumnName("used_at")
            .HasColumnType("TIMESTAMP")
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("TIMESTAMP");

        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.AccountId, x.Type });

        builder.HasOne(x => x.Account)
            .WithMany(a => a.AccountTokens)
            .HasForeignKey(x => x.AccountId)
            .HasConstraintName("fk_account_token_account")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
