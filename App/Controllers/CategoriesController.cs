using Domain.Contracts.Store;
using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace App.Controllers;

[Authorize]
[Route("api/categories")]
public class CategoriesController : BaseApiController
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IImageStorageService _imageStorage;

    public CategoriesController(
        DataContext context,
        ICurrentUserService currentUser,
        IImageStorageService imageStorage)
    {
        _context = context;
        _currentUser = currentUser;
        _imageStorage = imageStorage;
    }

    [HttpGet]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var items = await _context.StoreCategories
            .AsNoTracking()
            .Where(c => c.OwnerId == ownerId)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => new StoreCategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                IconKey = c.IconKey,
                ImageUrl = c.ImageUrl,
                ImagePublicId = c.ImagePublicId,
                SortOrder = c.SortOrder
            })
            .ToListAsync(cancellationToken);

        return FromResult(ResultsData<List<StoreCategoryDto>>.Success(items));
    }

    [HttpPost]
    public async Task<IActionResult> CreateCategory([FromBody] UpsertStoreCategoryRequest request, CancellationToken cancellationToken)
    {
        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
            return FromResult(ResultsData<StoreCategoryDto>.Error("Informe o nome da categoria."));

        if (name.Length > 60)
            name = name[..60];

        var ownerId = _currentUser.AccountId;
        var exists = await _context.StoreCategories
            .AnyAsync(c => c.OwnerId == ownerId && c.Name.ToLower() == name.ToLower(), cancellationToken);
        if (exists)
            return FromResult(ResultsData<StoreCategoryDto>.Error("Já existe uma categoria com esse nome."));

        var nextOrder = request.SortOrder > 0
            ? request.SortOrder
            : (await _context.StoreCategories
                .Where(c => c.OwnerId == ownerId)
                .Select(c => (int?)c.SortOrder)
                .MaxAsync(cancellationToken) ?? -1) + 1;

        var entity = new StoreCategory
        {
            OwnerId = ownerId,
            Name = name,
            IconKey = NormalizeIconKey(request.IconKey),
            ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim(),
            ImagePublicId = string.IsNullOrWhiteSpace(request.ImageUrl) || string.IsNullOrWhiteSpace(request.ImagePublicId)
                ? null
                : request.ImagePublicId.Trim(),
            SortOrder = nextOrder,
            CreatedAt = DateTime.UtcNow
        };

        _context.StoreCategories.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return FromResult(new ResultsData<StoreCategoryDto>(MapDto(entity), true, "Categoria criada com sucesso!"));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateCategory(int id, [FromBody] UpsertStoreCategoryRequest request, CancellationToken cancellationToken)
    {
        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
            return FromResult(ResultsData<StoreCategoryDto>.Error("Informe o nome da categoria."));

        if (name.Length > 60)
            name = name[..60];

        var ownerId = _currentUser.AccountId;
        var existing = await _context.StoreCategories
            .FirstOrDefaultAsync(c => c.Id == id && c.OwnerId == ownerId, cancellationToken);
        if (existing == null)
            return FromResult(ResultsData<StoreCategoryDto>.Error("Categoria não encontrada."));

        var duplicate = await _context.StoreCategories
            .AnyAsync(c => c.OwnerId == ownerId && c.Id != id && c.Name.ToLower() == name.ToLower(), cancellationToken);
        if (duplicate)
            return FromResult(ResultsData<StoreCategoryDto>.Error("Já existe outra categoria com esse nome."));

        var oldName = existing.Name;
        var oldPublicId = existing.ImagePublicId;

        existing.Name = name;
        existing.SortOrder = request.SortOrder;
        existing.IconKey = NormalizeIconKey(request.IconKey);
        existing.ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
        existing.ImagePublicId = string.IsNullOrWhiteSpace(request.ImageUrl) || string.IsNullOrWhiteSpace(request.ImagePublicId)
            ? null
            : request.ImagePublicId.Trim();

        // Propagate category rename to existing recipes for this account
        if (!string.Equals(oldName, name, StringComparison.Ordinal))
        {
            var recipesToUpdate = await _context.Recipes
                .Where(r => r.OwnerId == ownerId && r.Category != null && r.Category.ToLower() == oldName.ToLower())
                .ToListAsync(cancellationToken);

            foreach (var recipe in recipesToUpdate)
            {
                recipe.Category = name;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(oldPublicId)
            && !string.Equals(oldPublicId, existing.ImagePublicId, StringComparison.Ordinal))
        {
            await _imageStorage.DeleteImageAsync(oldPublicId, cancellationToken);
        }

        return FromResult(new ResultsData<StoreCategoryDto>(MapDto(existing), true, "Categoria atualizada com sucesso!"));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.StoreCategories
            .FirstOrDefaultAsync(c => c.Id == id && c.OwnerId == ownerId, cancellationToken);
        if (existing == null)
            return FromResult(ResultsData<bool>.Error("Categoria não encontrada."));

        var oldPublicId = existing.ImagePublicId;

        _context.StoreCategories.Remove(existing);
        await _context.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(oldPublicId))
        {
            await _imageStorage.DeleteImageAsync(oldPublicId, cancellationToken);
        }

        return FromResult(new ResultsData<bool>(true, true, "Categoria removida."));
    }

    [HttpPost("upload-image")]
    public async Task<IActionResult> UploadCategoryImage(IFormFile file, CancellationToken cancellationToken)
    {
        var result = await ImageUploadHelper.UploadValidatedAsync(
            file,
            _imageStorage,
            _currentUser.AccountId,
            "categories",
            cancellationToken);
        return FromResult(result);
    }

    private static string? NormalizeIconKey(string? iconKey)
    {
        if (string.IsNullOrWhiteSpace(iconKey)) return null;
        var trimmed = iconKey.Trim().ToLowerInvariant();
        return trimmed.Length > 60 ? trimmed[..60] : trimmed;
    }

    private static StoreCategoryDto MapDto(StoreCategory c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        IconKey = c.IconKey,
        ImageUrl = c.ImageUrl,
        ImagePublicId = c.ImagePublicId,
        SortOrder = c.SortOrder
    };
}
