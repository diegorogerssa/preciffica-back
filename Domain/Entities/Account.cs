namespace Domain.Entities;

public class Account
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string? DisplayName { get; set; }
    public string? AvatarUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public bool EmailVerified { get; set; } = false;
    public DateTime? EmailVerifiedAt { get; set; }
    public bool OnboardingCompleted { get; set; } = false;
    public bool CatalogEnabled { get; set; } = false;
    public string? StoreName { get; set; }
    public string? StoreBio { get; set; }
    public string? StoreWhatsApp { get; set; }
    public string? StoreLogoUrl { get; set; }
    public string? StoreLogoPublicId { get; set; }
    public string? StoreBannerTitle { get; set; }
    public string? StoreBannerSubtitle { get; set; }
    public string? StoreBannerImageUrl { get; set; }
    public string? StoreBannerImagePublicId { get; set; }
    public string? StorePromoTitle { get; set; }
    public string? StorePromoSubtitle { get; set; }
    public string StoreTheme { get; set; } = "sweet-gold";
    public string? StoreCustomColorsJson { get; set; }
    public string? StoreAllCategoryImageUrl { get; set; }
    public string? StoreAllCategoryImagePublicId { get; set; }
    public string? StoreAllCategoryIconKey { get; set; }
    public string? StoreAnnouncementBar { get; set; }
    public string StoreBannerMode { get; set; } = "custom";
    public int? StoreBannerRecipeId { get; set; }
    public bool ShowBanner { get; set; } = true;
    public bool ShowFeaturedSection { get; set; } = true;
    public bool ShowBestSellerBadge { get; set; } = true;
    public bool ShowWeightAndYield { get; set; } = true;
    public bool ShowProductQuestionButton { get; set; } = false;
    public string? StoreWhatsAppGreeting { get; set; }
    public string? StoreCheckoutFieldsJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ExternalLogin> ExternalLogins { get; set; } = new List<ExternalLogin>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<AccountToken> AccountTokens { get; set; } = new List<AccountToken>();
}
