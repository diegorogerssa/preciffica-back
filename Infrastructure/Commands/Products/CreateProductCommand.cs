using Domain.Results;
namespace Infrastructure.Commands.Products;

public class CreateProductCommand
{
    public string Name { get; set; } = string.Empty;
    public int PackageQuantity { get; set; }
    public decimal Price { get; set; }
    public string? Supplier { get; set; }
    public string Unit { get; set; } = "g";
    public decimal? UnitWeightGrams { get; set; }
}
