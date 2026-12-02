using Domain.Entities;
using System.Threading;

namespace Domain.Repository;

public interface IProductRepository
{
    Task<List<Product>> GetAllProducts(CancellationToken cancellationToken);
    Task<int> CreateProduct(Product product, CancellationToken cancellationToken);
    Task<bool> UpdateProduct(Product product, CancellationToken cancellationToken);
    Task<bool> DeleteProduct(int id, CancellationToken cancellationToken);
}