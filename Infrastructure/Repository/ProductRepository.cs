using Domain.Entities;
using Domain.Repository;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public class ProductRepository : IProductRepository
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public ProductRepository(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<List<Product>> GetAllProducts(CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.Products
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetProductById(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId, cancellationToken);
    }

    public async Task<int> CreateProduct(Product product, CancellationToken cancellationToken)
    {
        product.OwnerId = _currentUser.AccountId;
        product.Unit = string.IsNullOrWhiteSpace(product.Unit) ? "g" : product.Unit.Trim().ToLowerInvariant();
        _context.Products.Add(product);
        await _context.SaveChangesAsync(cancellationToken);

        _context.PriceHistories.Add(new PriceHistory
        {
            ProductId = product.Id,
            Price = product.Price,
            PurchaseDate = DateTime.UtcNow,
            Supplier = string.IsNullOrWhiteSpace(product.Supplier) ? "Fornecedor padrão" : product.Supplier.Trim()
        });
        await _context.SaveChangesAsync(cancellationToken);

        return product.Id;
    }

    public async Task<bool> UpdateProduct(Product product, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == product.Id && p.OwnerId == ownerId, cancellationToken);
        if (existing == null) return false;

        var priceChanged = existing.Price != product.Price;
        var costChanged = priceChanged || existing.PackageQuantity != product.PackageQuantity;

        existing.Name = product.Name;
        existing.PackageQuantity = product.PackageQuantity;
        existing.Price = product.Price;
        existing.Supplier = product.Supplier;
        existing.Unit = string.IsNullOrWhiteSpace(product.Unit) ? "g" : product.Unit.Trim().ToLowerInvariant();

        if (priceChanged)
        {
            _context.PriceHistories.Add(new PriceHistory
            {
                ProductId = existing.Id,
                Price = existing.Price,
                PurchaseDate = DateTime.UtcNow,
                Supplier = string.IsNullOrWhiteSpace(existing.Supplier) ? "Fornecedor padrão" : existing.Supplier.Trim()
            });
        }

        if (costChanged)
        {
            await RecalculateAffectedRecipesIfEnabled(existing.Id, ownerId, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId, cancellationToken);
        if (product == null) return false;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> IsProductUsedInRecipes(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.RecipeProducts
            .AnyAsync(rp => rp.ProductId == id && rp.Recipe.OwnerId == ownerId, cancellationToken);
    }

    public async Task<List<PriceHistory>> GetPriceHistory(int productId, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        return await _context.PriceHistories
            .Where(ph => ph.ProductId == productId && ph.Product.OwnerId == ownerId)
            .OrderBy(ph => ph.PurchaseDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> AddPurchase(int productId, decimal price, string supplier, DateTime purchaseDate, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId && p.OwnerId == ownerId, cancellationToken);
        if (existing == null) return false;

        var cleanSupplier = string.IsNullOrWhiteSpace(supplier) ? (existing.Supplier ?? "Fornecedor padrão") : supplier.Trim();

        _context.PriceHistories.Add(new PriceHistory
        {
            ProductId = productId,
            Price = price,
            PurchaseDate = purchaseDate,
            Supplier = cleanSupplier
        });

        var priceChanged = existing.Price != price;
        existing.Price = price;
        existing.Supplier = cleanSupplier;

        if (priceChanged)
        {
            await RecalculateAffectedRecipesIfEnabled(existing.Id, ownerId, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task RecalculateAffectedRecipesIfEnabled(int productId, int ownerId, CancellationToken cancellationToken)
    {
        var settings = await _context.GlobalSettings
            .FirstOrDefaultAsync(s => s.OwnerId == ownerId, cancellationToken);
        if (settings == null || !settings.AutoRecalculateRecipeCost) return;

        var affectedRecipes = await _context.Recipes
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .Where(r => r.OwnerId == ownerId && r.RecipeProducts.Any(rp => rp.ProductId == productId))
            .ToListAsync(cancellationToken);

        foreach (var recipe in affectedRecipes)
        {
            var newBaseCost = Math.Round(recipe.RecipeProducts.Sum(rp =>
                rp.Product != null && rp.Product.PackageQuantity > 0
                    ? (rp.Product.Price / rp.Product.PackageQuantity) * rp.Quantity
                    : 0m), 2);

            recipe.Cost = newBaseCost;
            var costWithTaxes = newBaseCost * (1m + (recipe.FixedCostsPercentage + recipe.VariableCostsPercentage) / 100m);
            var safeYield = recipe.Yield > 0 ? recipe.Yield : 1m;
            var unitBaseSale = (costWithTaxes * (1m + recipe.ProfitPercentage / 100m)) / safeYield;
            var directDenom = 1m - recipe.CardFeePercentage / 100m;
            var platformDenom = 1m - recipe.PlatformFeePercentage / 100m;
            recipe.SuggestedPrice = directDenom > 0 ? Math.Round(unitBaseSale / directDenom, 2) : 0m;
            recipe.SuggestedPlatformPrice = platformDenom > 0 ? Math.Round(unitBaseSale / platformDenom, 2) : 0m;
        }
    }
}
