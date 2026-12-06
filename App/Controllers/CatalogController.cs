using Domain.Entities.Enums;
using Domain.Results;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

public class PublicCatalogItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public bool IsFeatured { get; set; }
    public decimal FinalWeight { get; set; }
    public decimal Yield { get; set; }
    public decimal FinalPrice { get; set; }
    public string? ImageUrl { get; set; }
    public List<string> ImageUrls { get; set; } = new();
}

public class PublicCatalogDto
{
    public string Username { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string? StoreBio { get; set; }
    public string? StoreWhatsApp { get; set; }
    public string? AvatarUrl { get; set; }
    public string? StoreLogoUrl { get; set; }
    public string? StoreBannerTitle { get; set; }
    public string? StoreBannerSubtitle { get; set; }
    public string? StoreBannerImageUrl { get; set; }
    public string? StorePromoTitle { get; set; }
    public string? StorePromoSubtitle { get; set; }
    public List<string> Categories { get; set; } = new();
    public List<int> FeaturedItemIds { get; set; } = new();
    public List<PublicCatalogItemDto> Items { get; set; } = new();
}

[Route("api/catalog")]
public class CatalogController : BaseApiController
{
    private const int MaxFeaturedItems = 8;
    private readonly DataContext _context;

    public CatalogController(DataContext context)
    {
        _context = context;
    }

    [HttpGet("{username}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublicCatalog(string username, CancellationToken cancellationToken)
    {
        var normalized = (username ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
            return NotFound(ResultsData<PublicCatalogDto>.Error("Vitrine não encontrada."));

        var account = await _context.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Username == normalized && a.IsActive, cancellationToken);

        if (account == null || !account.CatalogEnabled || !account.EmailVerified)
            return NotFound(ResultsData<PublicCatalogDto>.Error("Esta vitrine não está disponível no momento."));

        var recipes = await _context.Recipes
            .AsNoTracking()
            .Where(r => r.OwnerId == account.Id && r.ShowInCatalog)
            .Include(r => r.Images)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);

        var items = recipes.Select(r =>
        {
            var imageUrls = r.Images
                .OrderBy(img => img.SortOrder)
                .Select(img => img.Url)
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .ToList();

            if (imageUrls.Count == 0 && !string.IsNullOrWhiteSpace(r.ImageUrl))
            {
                imageUrls.Add(r.ImageUrl);
            }

            return new PublicCatalogItemDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                Category = string.IsNullOrWhiteSpace(r.Category) ? null : r.Category.Trim(),
                IsFeatured = r.IsFeatured,
                FinalWeight = r.FinalWeight,
                Yield = r.Yield > 0 ? r.Yield : 1m,
                FinalPrice = r.FinalPrice > 0 ? r.FinalPrice : r.SuggestedPrice,
                ImageUrl = imageUrls.FirstOrDefault(),
                ImageUrls = imageUrls
            };
        }).ToList();

        var publishedIds = items.Select(i => i.Id).ToHashSet();

        // Ranking automático "Mais Pedidos do Momento": soma quantidades em pedidos não cancelados
        var salesRanking = await _context.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.OwnerId == account.Id
                         && oi.Order.Status != StatusOrderEnum.Cancelled
                         && publishedIds.Contains(oi.RecipeId))
            .GroupBy(oi => oi.RecipeId)
            .Select(g => new { RecipeId = g.Key, TotalSold = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.TotalSold)
            .Take(MaxFeaturedItems)
            .ToListAsync(cancellationToken);

        var featuredIds = new List<int>();
        foreach (var item in items.Where(i => i.IsFeatured))
        {
            if (featuredIds.Count >= MaxFeaturedItems) break;
            if (!featuredIds.Contains(item.Id)) featuredIds.Add(item.Id);
        }
        foreach (var sold in salesRanking)
        {
            if (featuredIds.Count >= MaxFeaturedItems) break;
            if (!featuredIds.Contains(sold.RecipeId)) featuredIds.Add(sold.RecipeId);
        }
        foreach (var item in items.OrderByDescending(i => i.ImageUrls.Count > 0).ThenBy(i => i.Name))
        {
            if (featuredIds.Count >= MaxFeaturedItems) break;
            if (!featuredIds.Contains(item.Id)) featuredIds.Add(item.Id);
        }

        var categories = items
            .Where(i => !string.IsNullOrWhiteSpace(i.Category))
            .Select(i => i.Category!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var dto = new PublicCatalogDto
        {
            Username = account.Username,
            StoreName = !string.IsNullOrWhiteSpace(account.StoreName)
                ? account.StoreName
                : (!string.IsNullOrWhiteSpace(account.DisplayName) ? account.DisplayName : account.Username),
            StoreBio = account.StoreBio,
            StoreWhatsApp = account.StoreWhatsApp,
            AvatarUrl = account.AvatarUrl,
            StoreLogoUrl = !string.IsNullOrWhiteSpace(account.StoreLogoUrl) ? account.StoreLogoUrl : account.AvatarUrl,
            StoreBannerTitle = account.StoreBannerTitle,
            StoreBannerSubtitle = account.StoreBannerSubtitle,
            StoreBannerImageUrl = account.StoreBannerImageUrl,
            StorePromoTitle = account.StorePromoTitle,
            StorePromoSubtitle = account.StorePromoSubtitle,
            Categories = categories,
            FeaturedItemIds = featuredIds,
            Items = items
        };

        return Ok(ResultsData<PublicCatalogDto>.Success(dto));
    }
}
