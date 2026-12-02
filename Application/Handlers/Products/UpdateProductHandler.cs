using Domain.Entities;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Products;
using MediatR;

namespace Application.Handlers.Products;

public class UpdateProductHandler : IRequestHandler<UpdateProductCommand, ResultsData<bool>>
{
    private readonly IProductRepository _repository;

    public UpdateProductHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = new Product
        {
            Id = request.Id,
            Name = request.Name,
            PackageQuantity = request.PackageQuantity,
            Price = request.Price,
            Supplier = request.Supplier
        };

        var success = await _repository.UpdateProduct(product, cancellationToken);
        
        return success 
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Product not found");
    }
}
