using Domain.Entities;
using System.Threading;

namespace Domain.Repository;

public interface IProductRepository
{
    Task<List<Product>> GetAllProducts(CancellationToken cancellationToken);
    Task<Product?> GetProductById(int id, CancellationToken cancellationToken);
    Task<int> CreateProduct(Product product, CancellationToken cancellationToken);
    Task<bool> UpdateProduct(Product product, CancellationToken cancellationToken);
    Task<bool> DeleteProduct(int id, CancellationToken cancellationToken);
    Task<bool> IsProductUsedInRecipes(int id, CancellationToken cancellationToken);
    Task<int> CountLinkedRecipes(int id, CancellationToken cancellationToken);
    Task<List<PriceHistory>> GetPriceHistory(int productId, CancellationToken cancellationToken);
    Task<bool> AddPurchase(int productId, decimal price, string supplier, DateTime purchaseDate, CancellationToken cancellationToken);
}