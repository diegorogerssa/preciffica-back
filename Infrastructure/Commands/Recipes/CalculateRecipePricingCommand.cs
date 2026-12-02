using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Recipes;

public class CalculateRecipePricingCommand : IRequest<ResultsData<RecipePricingResult>>
{
    public decimal Cost { get; set; }
    public decimal DesiredMarginPercentage { get; set; } = 30; // Default 30% margin
}

public class RecipePricingResult
{
    public decimal Cost { get; set; }
    public decimal Margin { get; set; }
    public decimal SuggestedPrice { get; set; }
    public decimal MarginPercentage { get; set; }
}
