using Domain.Entities.Enums;

namespace Domain.Entities;

public class Recipe
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Cost { get; set; }
    public string? ImageUrl { get; set; }
    
    // Financial Configuration (Individual per Recipe)
    public decimal FixedCostsPercentage { get; set; }      // % Custos Fixos/Impostos
    public decimal VariableCostsPercentage { get; set; }   // % Custos Variáveis
    public decimal CardFeePercentage { get; set; }         // % Taxa de Cartão
    public decimal PlatformFeePercentage { get; set; }     // % Taxa de Plataforma
    
    // Pricing (Calculated)
    public decimal SuggestedPrice { get; set; }            // Preço Sugerido (calculado)
    public decimal FinalPrice { get; set; }                // Preço Final (editável)
    
    public ICollection<RecipeProduct> RecipeProducts { get; set; } = new List<RecipeProduct>();
}