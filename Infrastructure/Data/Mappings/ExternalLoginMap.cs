using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class ExternalLoginMap : IEntityTypeConfiguration<ExternalLogin>
{
    public void Configure(EntityTypeBuilder<ExternalLogin> builder)
    {
        builder.ToTable("ExternalLogin");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.AccountId)
            .IsRequired()
            .HasColumnName("account_id");

        builder.Property(x => x.Provider)
            .IsRequired()
            .HasColumnName("provider")
            .HasColumnType("VARCHAR")
            .HasMaxLength(50);

        builder.Property(x => x.ProviderKey)
            .IsRequired()
            .HasColumnName("provider_key")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);

        builder.Property(x => x.ProviderEmail)
            .HasColumnName("provider_email")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("TIMESTAMP");

        builder.HasIndex(x => new { x.Provider, x.ProviderKey }).IsUnique();

        builder.HasOne(x => x.Account)
            .WithMany(a => a.ExternalLogins)
            .HasForeignKey(x => x.AccountId)
            .HasConstraintName("fk_external_login_account")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
