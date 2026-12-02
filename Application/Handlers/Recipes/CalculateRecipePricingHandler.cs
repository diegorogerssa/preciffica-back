using Domain.Results;
using Infrastructure.Commands.Recipes;
using MediatR;

namespace Application.Handlers.Recipes;

public class CalculateRecipePricingHandler : IRequestHandler<CalculateRecipePricingCommand, ResultsData<RecipePricingResult>>
{
    public Task<ResultsData<RecipePricingResult>> Handle(CalculateRecipePricingCommand request, CancellationToken cancellationToken)
    {
        // Calculate pricing based on cost and desired margin
        var margin = request.Cost * (request.DesiredMarginPercentage / 100);
        var suggestedPrice = request.Cost + margin;

        var result = new RecipePricingResult
        {
            Cost = request.Cost,
            Margin = margin,
            SuggestedPrice = suggestedPrice,
            MarginPercentage = request.DesiredMarginPercentage
        };

        return Task.FromResult(new ResultsData<RecipePricingResult>(result, true));
    }
}
