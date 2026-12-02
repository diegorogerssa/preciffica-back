using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Products;

public class CreateProductCommand : IRequest<ResultsData<int>>
{
    public string Name { get; set; }
    public int PackageQuantity { get; set; }
    public decimal Price { get; set; }
    public string? Supplier { get; set; }
}
