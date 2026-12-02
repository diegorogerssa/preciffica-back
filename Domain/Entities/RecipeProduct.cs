using Domain.Entities.Enums;

namespace Domain.Entities;

public class RecipeProduct
{
    public int RecipeId { get; set; }
    public Recipe Recipe { get; set; }
    
    public int ProductId { get; set; }
    public Product Product { get; set; }
    
    public decimal Quantity { get; set; }
    public UnitOfMeasure UnitOfMeasure { get; set; }
}