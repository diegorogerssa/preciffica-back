using Domain.Contracts.Recipes;
using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Recipes;
namespace Application.Handlers.Recipes;

public class CreateRecipeHandler
{
    private readonly IRecipeRepository _repository;

    public CreateRecipeHandler(IRecipeRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<int>> Handle(CreateRecipeCommand request, CancellationToken cancellationToken)
    {
        var recipe = new Recipe
        {
            Name = request.Name,
            Cost = request.Cost,
            FinalPrice = request.FinalPrice,
            ImageUrl = request.ImageUrl,
            RecipeProducts = request.Ingredients?.Select(i => new RecipeProduct
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity
            }).ToList() ?? new List<RecipeProduct>()
        };

        var recipeId = await _repository.CreateRecipe(recipe, cancellationToken);
        return new ResultsData<int>(recipeId);
    }
}
