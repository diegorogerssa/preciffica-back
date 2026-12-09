using Domain.Entities.Enums;

namespace Domain.Entities;

public class Recipe
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string Name { get; set; }
    public decimal Cost { get; set; }
    public decimal FinalWeight { get; set; }
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImagePublicId { get; set; }
    public string? Category { get; set; }
    public bool IsFeatured { get; set; } = false;
    public bool ShowInCatalog { get; set; } = true;
    public bool IsSubRecipe { get; set; } = false;

    public Account Owner { get; set; } = null!;
    
    // Financial Configuration (Individual per Recipe)
    public decimal FixedCostsPercentage { get; set; }      // % Custos Fixos/Impostos
    public decimal VariableCostsPercentage { get; set; }   // % Custos Variáveis
    public decimal ProfitPercentage { get; set; } = 100m;  // % Lucro Geral (markup sobre custo com impostos)
    public decimal Yield { get; set; } = 1m;               // Rendimento (ex.: 1 bolo ou 50 brigadeiros)
    public decimal CardFeePercentage { get; set; }         // % Taxa de Cartão
    public decimal PlatformFeePercentage { get; set; }     // % Taxa de Plataforma
    
    // Pricing (Calculated)
    public decimal SuggestedPrice { get; set; }            // Preço Sugerido Venda Direta (calculado)
    public decimal SuggestedPlatformPrice { get; set; }    // Preço Sugerido Plataforma/iFood (calculado)
    public decimal FinalPrice { get; set; }                // Preço Final (editável)
    
    public ICollection<RecipeProduct> RecipeProducts { get; set; } = new List<RecipeProduct>();
    public ICollection<RecipeImage> Images { get; set; } = new List<RecipeImage>();
    public ICollection<RecipePriceHistory> PriceHistories { get; set; } = new List<RecipePriceHistory>();
    public ICollection<RecipeSubRecipe> SubRecipes { get; set; } = new List<RecipeSubRecipe>();
    public ICollection<RecipeSubRecipe> UsedInRecipes { get; set; } = new List<RecipeSubRecipe>();
}