using Domain.Entities;
using Domain.Repository;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public class ProductRepository : IProductRepository
{
    private readonly DataContext _context;

    public ProductRepository(DataContext context)
    {
        _context = context;
    }

    public async Task<List<Product>> GetAllProducts(CancellationToken cancellationToken)
    {
        return await _context.Products
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetProductById(int id, CancellationToken cancellationToken)
    {
        return await _context.Products.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task<int> CreateProduct(Product product, CancellationToken cancellationToken)
    {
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
        var existing = await _context.Products.FindAsync(new object[] { product.Id }, cancellationToken);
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
            await RecalculateAffectedRecipesIfEnabled(existing.Id, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        var product = await _context.Products.FindAsync(new object[] { id }, cancellationToken);
        if (product == null) return false;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> IsProductUsedInRecipes(int id, CancellationToken cancellationToken)
    {
        return await _context.RecipeProducts.AnyAsync(rp => rp.ProductId == id, cancellationToken);
    }

    public async Task<List<PriceHistory>> GetPriceHistory(int productId, CancellationToken cancellationToken)
    {
        return await _context.PriceHistories
            .Where(ph => ph.ProductId == productId)
            .OrderBy(ph => ph.PurchaseDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> AddPurchase(int productId, decimal price, string supplier, DateTime purchaseDate, CancellationToken cancellationToken)
    {
        var existing = await _context.Products.FindAsync(new object[] { productId }, cancellationToken);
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
            await RecalculateAffectedRecipesIfEnabled(existing.Id, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task RecalculateAffectedRecipesIfEnabled(int productId, CancellationToken cancellationToken)
    {
        var settings = await _context.GlobalSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings == null || !settings.AutoRecalculateRecipeCost) return;

        var totalProfitPct = settings.CompanyProfitPercentage + settings.SalaryProfitPercentage;
        var affectedRecipes = await _context.Recipes
            .Include(r => r.RecipeProducts)
            .ThenInclude(rp => rp.Product)
            .Where(r => r.RecipeProducts.Any(rp => rp.ProductId == productId))
            .ToListAsync(cancellationToken);

        foreach (var recipe in affectedRecipes)
        {
            var newBaseCost = Math.Round(recipe.RecipeProducts.Sum(rp =>
                rp.Product != null && rp.Product.PackageQuantity > 0
                    ? (rp.Product.Price / rp.Product.PackageQuantity) * rp.Quantity
                    : 0m), 2);

            recipe.Cost = newBaseCost;
            var costWithTaxes = newBaseCost * (1m + (recipe.FixedCostsPercentage + recipe.VariableCostsPercentage) / 100m);
            var directDenom = 1m - (totalProfitPct + recipe.CardFeePercentage) / 100m;
            var platformDenom = 1m - (totalProfitPct + recipe.CardFeePercentage + recipe.PlatformFeePercentage) / 100m;
            recipe.SuggestedPrice = directDenom > 0 ? Math.Round(costWithTaxes / directDenom, 2) : 0m;
            recipe.SuggestedPlatformPrice = platformDenom > 0 ? Math.Round(costWithTaxes / platformDenom, 2) : 0m;
        }
    }
}
