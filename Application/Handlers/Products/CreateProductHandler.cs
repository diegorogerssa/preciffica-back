using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Products;
using MediatR;

namespace Application.Handlers.Products;

public class CreateProductHandler : IRequestHandler<CreateProductCommand, ResultsData<int>>
{
    private readonly IProductRepository _repository;

    public CreateProductHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<int>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var product = new Product
        {
            Name = request.Name,
            PackageQuantity = request.PackageQuantity,
            Price = request.Price,
            Supplier = request.Supplier
        };

        var productId = await _repository.CreateProduct(product, cancellationToken);
        return new ResultsData<int>(productId);
    }
}
