namespace Domain.Entities;

public class RecipePriceHistory
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public decimal Cost { get; set; }
    public decimal SuggestedPrice { get; set; }
    public decimal SuggestedPlatformPrice { get; set; }
    public DateTime RecordedAt { get; set; }
    public string Reason { get; set; } = string.Empty;

    public Recipe Recipe { get; set; } = null!;
}
