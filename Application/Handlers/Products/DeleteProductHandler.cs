using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Products;
namespace Application.Handlers.Products;

public class DeleteProductHandler
{
    private readonly IProductRepository _repository;

    public DeleteProductHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var inUse = await _repository.IsProductUsedInRecipes(request.Id, cancellationToken);
        if (inUse)
        {
            return new ResultsData<bool>(
                false,
                false,
                "Não é possível excluir este ingrediente pois ele está vinculado a uma ou mais receitas.");
        }

        var success = await _repository.DeleteProduct(request.Id, cancellationToken);
        
        return success 
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Ingrediente não encontrado.");
    }
}
