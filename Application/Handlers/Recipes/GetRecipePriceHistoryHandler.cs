using Domain.Contracts.Recipes;
using Domain.Repository;
using Domain.Results;

namespace Application.Handlers.Recipes;

public class GetRecipePriceHistoryHandler
{
    private readonly IRecipeRepository _repository;

    public GetRecipePriceHistoryHandler(IRecipeRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<RecipePriceHistoryDto>>> Handle(int recipeId, CancellationToken cancellationToken)
    {
        var history = await _repository.GetRecipePriceHistory(recipeId, cancellationToken);
        if (history == null)
        {
            return new ResultsData<List<RecipePriceHistoryDto>>(null, false, "Receita não encontrada.");
        }

        var dtos = history.Select(h => new RecipePriceHistoryDto
        {
            Id = h.Id,
            RecipeId = h.RecipeId,
            Cost = h.Cost,
            SuggestedPrice = h.SuggestedPrice,
            SuggestedPlatformPrice = h.SuggestedPlatformPrice,
            RecordedAt = h.RecordedAt,
            Reason = h.Reason
        }).ToList();

        return new ResultsData<List<RecipePriceHistoryDto>>(dtos, true);
    }
}
