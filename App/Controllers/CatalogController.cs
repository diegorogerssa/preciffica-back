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
    public decimal FinalWeight { get; set; }
    public decimal Yield { get; set; }
    public decimal FinalPrice { get; set; }
    public string? ImageUrl { get; set; }
}

public class PublicCatalogDto
{
    public string Username { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string? StoreBio { get; set; }
    public string? StoreWhatsApp { get; set; }
    public string? AvatarUrl { get; set; }
    public List<PublicCatalogItemDto> Items { get; set; } = new();
}

[Route("api/catalog")]
public class CatalogController : BaseApiController
{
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

        var items = await _context.Recipes
            .AsNoTracking()
            .Where(r => r.OwnerId == account.Id && r.ShowInCatalog)
            .OrderBy(r => r.Name)
            .Select(r => new PublicCatalogItemDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                FinalWeight = r.FinalWeight,
                Yield = r.Yield > 0 ? r.Yield : 1m,
                FinalPrice = r.FinalPrice > 0 ? r.FinalPrice : r.SuggestedPrice,
                ImageUrl = r.ImageUrl
            })
            .ToListAsync(cancellationToken);

        var dto = new PublicCatalogDto
        {
            Username = account.Username,
            StoreName = !string.IsNullOrWhiteSpace(account.StoreName)
                ? account.StoreName
                : (!string.IsNullOrWhiteSpace(account.DisplayName) ? account.DisplayName : account.Username),
            StoreBio = account.StoreBio,
            StoreWhatsApp = account.StoreWhatsApp,
            AvatarUrl = account.AvatarUrl,
            Items = items
        };

        return Ok(ResultsData<PublicCatalogDto>.Success(dto));
    }
}
