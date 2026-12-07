namespace Domain.Entities;
public class Product
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string Name { get; set; }
    public int PackageQuantity { get; set; }
    public decimal Price { get; set; }
    public string? Supplier { get; set; }
    public string Unit { get; set; } = "g"; // g, ml, un
    public decimal? UnitWeightGrams { get; set; }

    public Account Owner { get; set; } = null!;
    
    public ICollection<HistoricalProductPrice> PricesProducts { get; set; } = new List<HistoricalProductPrice>();
    public ICollection<RecipeProduct> RecipeProducts { get; set; } = new List<RecipeProduct>();
    public ICollection<PriceHistory> PriceHistories { get; set; } = new List<PriceHistory>();
}
