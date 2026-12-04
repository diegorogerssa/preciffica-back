using Domain.Entities;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Products;

namespace Application.Handlers.Products;

public class GetProductByIdHandler
{
    private readonly IProductRepository _repository;

    public GetProductByIdHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<Product>> Handle(int id, CancellationToken cancellationToken)
    {
        var product = await _repository.GetProductById(id, cancellationToken);
        if (product == null)
        {
            return new ResultsData<Product>(null!, false, "Ingrediente não encontrado.");
        }

        return new ResultsData<Product>(product, true);
    }
}

public class GetProductPriceHistoryHandler
{
    private readonly IProductRepository _repository;

    public GetProductPriceHistoryHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<PriceHistoryDto>>> Handle(GetPriceHistoryQuery request, CancellationToken cancellationToken)
    {
        var history = await _repository.GetPriceHistory(request.ProductId, cancellationToken);
        var dtos = history.Select(h => new PriceHistoryDto
        {
            Id = h.Id,
            Price = h.Price,
            PurchaseDate = h.PurchaseDate,
            Supplier = h.Supplier
        }).ToList();

        return new ResultsData<List<PriceHistoryDto>>(dtos, true);
    }
}

public class AddProductPurchaseHandler
{
    private readonly IProductRepository _repository;

    public AddProductPurchaseHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(AddPriceHistoryCommand request, CancellationToken cancellationToken)
    {
        if (request.Price < 0)
        {
            return new ResultsData<bool>(false, false, "O preço pago não pode ser negativo.");
        }

        var purchaseDate = request.PurchaseDate == default ? DateTime.UtcNow : request.PurchaseDate;
        var success = await _repository.AddPurchase(
            request.ProductId,
            request.Price,
            request.Supplier ?? string.Empty,
            purchaseDate,
            cancellationToken);

        return success
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Ingrediente não encontrado.");
    }
}
