using Domain.Contracts;
using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Products;
using MediatR;
using Infrastructure.Data; // Added for DataContext

namespace Application.Handlers;

public class GetAllProductsHandler : IRequestHandler<GetProductsCommand, ResultsData<List<Product>>>
{
    private readonly IProductRepository _repository;

    public GetAllProductsHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<Product>>> Handle(GetProductsCommand request, CancellationToken cancellationToken = default)
    {
        var products = await _repository.GetAllProducts(cancellationToken);
        return new ResultsData<List<Product>>(products);
    }
}