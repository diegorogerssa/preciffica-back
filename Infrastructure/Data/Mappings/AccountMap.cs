using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class AccountMap : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("Account");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Username)
            .IsRequired()
            .HasColumnName("username")
            .HasColumnType("VARCHAR")
            .HasMaxLength(50);

        builder.Property(x => x.Email)
            .IsRequired()
            .HasColumnName("email")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);

        builder.Property(x => x.PasswordHash)
            .HasColumnName("password_hash")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(x => x.DisplayName)
            .HasColumnName("display_name")
            .HasColumnType("VARCHAR")
            .HasMaxLength(150)
            .IsRequired(false);

        builder.Property(x => x.AvatarUrl)
            .HasColumnName("avatar_url")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasColumnName("is_active")
            .HasDefaultValue(true);

        builder.Property(x => x.EmailVerified)
            .IsRequired()
            .HasColumnName("email_verified")
            .HasDefaultValue(false);

        builder.Property(x => x.EmailVerifiedAt)
            .HasColumnName("email_verified_at")
            .HasColumnType("TIMESTAMP")
            .IsRequired(false);

        builder.Property(x => x.CatalogEnabled)
            .IsRequired()
            .HasColumnName("catalog_enabled")
            .HasDefaultValue(false);

        builder.Property(x => x.StoreName)
            .HasColumnName("store_name")
            .HasColumnType("VARCHAR")
            .HasMaxLength(150)
            .IsRequired(false);

        builder.Property(x => x.StoreBio)
            .HasColumnName("store_bio")
            .HasColumnType("TEXT")
            .IsRequired(false);

        builder.Property(x => x.StoreWhatsApp)
            .HasColumnName("store_whatsapp")
            .HasColumnType("VARCHAR")
            .HasMaxLength(30)
            .IsRequired(false);

        builder.Property(x => x.StoreLogoUrl)
            .HasColumnName("store_logo_url")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(x => x.StoreLogoPublicId)
            .HasColumnName("store_logo_public_id")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(x => x.StoreBannerTitle)
            .HasColumnName("store_banner_title")
            .HasColumnType("VARCHAR")
            .HasMaxLength(150)
            .IsRequired(false);

        builder.Property(x => x.StoreBannerSubtitle)
            .HasColumnName("store_banner_subtitle")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255)
            .IsRequired(false);

        builder.Property(x => x.StoreBannerImageUrl)
            .HasColumnName("store_banner_image_url")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(x => x.StoreBannerImagePublicId)
            .HasColumnName("store_banner_image_public_id")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512)
            .IsRequired(false);

        builder.Property(x => x.StorePromoTitle)
            .HasColumnName("store_promo_title")
            .HasColumnType("VARCHAR")
            .HasMaxLength(150)
            .IsRequired(false);

        builder.Property(x => x.StorePromoSubtitle)
            .HasColumnName("store_promo_subtitle")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255)
            .IsRequired(false);

        builder.Property(x => x.StoreTheme)
            .IsRequired()
            .HasColumnName("store_theme")
            .HasColumnType("VARCHAR")
            .HasMaxLength(40)
            .HasDefaultValue("sweet-gold");

        builder.Property(x => x.ShowBanner)
            .IsRequired()
            .HasColumnName("show_banner")
            .HasDefaultValue(true);

        builder.Property(x => x.ShowFeaturedSection)
            .IsRequired()
            .HasColumnName("show_featured_section")
            .HasDefaultValue(true);

        builder.Property(x => x.StoreCheckoutFieldsJson)
            .HasColumnName("store_checkout_fields_json")
            .HasColumnType("TEXT")
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasColumnName("created_at")
            .HasColumnType("TIMESTAMP");

        builder.HasIndex(x => x.Username).IsUnique();
        builder.HasIndex(x => x.Email).IsUnique();
    }
}
