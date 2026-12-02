using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Products;
using MediatR;

namespace Application.Handlers.Products;

public class DeleteProductHandler : IRequestHandler<DeleteProductCommand, ResultsData<bool>>
{
    private readonly IProductRepository _repository;

    public DeleteProductHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var success = await _repository.DeleteProduct(request.Id, cancellationToken);
        
        return success 
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Product not found");
    }
}
