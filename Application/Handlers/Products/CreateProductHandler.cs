using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Products;
namespace Application.Handlers.Products;

public class CreateProductHandler
{
    private readonly IProductRepository _repository;

    public CreateProductHandler(IProductRepository repository)
    {
        _repository = repository;
    }

    private static readonly string[] AllowedUnits = { "g", "ml", "un" };

    public async Task<ResultsData<int>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return new ResultsData<int>(0, false, "O nome do ingrediente é obrigatório.");
        if (request.PackageQuantity <= 0)
            return new ResultsData<int>(0, false, "A quantidade da embalagem deve ser maior que zero.");
        if (request.PackageQuantity > 1_000_000m)
            return new ResultsData<int>(0, false, "A quantidade da embalagem não pode ultrapassar 1.000.000.");
        if (request.Price < 0)
            return new ResultsData<int>(0, false, "O preço não pode ser negativo.");
        if (request.Price > 10_000_000m)
            return new ResultsData<int>(0, false, "O preço não pode ultrapassar R$ 10.000.000,00.");
        if (request.UnitWeightGrams.HasValue && request.UnitWeightGrams.Value < 0)
            return new ResultsData<int>(0, false, "O peso aproximado por unidade não pode ser negativo.");
        if (request.UnitWeightGrams.HasValue && request.UnitWeightGrams.Value > 1_000_000m)
            return new ResultsData<int>(0, false, "O peso aproximado por unidade não pode ultrapassar 1.000.000 g.");

        var unit = string.IsNullOrWhiteSpace(request.Unit) ? "g" : request.Unit.Trim().ToLowerInvariant();
        if (!AllowedUnits.Contains(unit))
            return new ResultsData<int>(0, false, "Unidade de medida inválida. Utilize g, ml ou un.");

        var product = new Product
        {
            Name = request.Name.Trim(),
            PackageQuantity = request.PackageQuantity,
            Price = request.Price,
            Supplier = string.IsNullOrWhiteSpace(request.Supplier) ? null : request.Supplier.Trim(),
            Unit = unit,
            UnitWeightGrams = unit == "un" && request.UnitWeightGrams is > 0
                ? Math.Round(request.UnitWeightGrams.Value, 2)
                : null
        };

        var productId = await _repository.CreateProduct(product, cancellationToken);
        return new ResultsData<int>(productId);
    }
}
