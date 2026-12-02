using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Products;

public class UpdateProductCommand : IRequest<ResultsData<bool>>
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int PackageQuantity { get; set; }
    public decimal Price { get; set; }
    public string? Supplier { get; set; }
}
