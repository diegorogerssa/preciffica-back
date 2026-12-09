using Domain.Entities;
using Domain.Repository;
using Domain.Results;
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
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return new ResultsData<int>(0, false, "O nome da receita é obrigatório.");
        }

        if (request.Yield > 1_000_000m)
            return new ResultsData<int>(0, false, "O rendimento da receita não pode ultrapassar 1.000.000.");
        if (request.ProfitPercentage > 10_000m)
            return new ResultsData<int>(0, false, "O percentual de lucro não pode ultrapassar 10.000%.");
        if (request.FixedCostsPercentage < 0 || request.FixedCostsPercentage > 10_000m)
            return new ResultsData<int>(0, false, "Os custos fixos (%) devem estar entre 0% e 10.000%.");
        if (request.VariableCostsPercentage < 0 || request.VariableCostsPercentage > 10_000m)
            return new ResultsData<int>(0, false, "Os custos variáveis (%) devem estar entre 0% e 10.000%.");
        if (request.CardFeePercentage < 0 || request.CardFeePercentage >= 100m)
            return new ResultsData<int>(0, false, "A taxa de cartão (%) deve estar entre 0% e 99,99%.");
        if (request.PlatformFeePercentage < 0 || request.PlatformFeePercentage >= 100m)
            return new ResultsData<int>(0, false, "A taxa de plataforma (%) deve estar entre 0% e 99,99%.");

        var (isValid, error, images, coverUrl, coverPublicId) = RecipeMappingHelper.BuildRecipeImages(
            request.Images,
            request.ImageUrl,
            request.ImagePublicId);

        if (!isValid)
        {
            return new ResultsData<int>(0, false, error!);
        }

        var subRecipesInput = (request.SubRecipes ?? new List<RecipeSubRecipeInput>())
            .Select(s => (s.SubRecipeId, s.Factor))
            .ToList();
        var (subValid, subError) = await _repository.ValidateSubRecipes(null, subRecipesInput, cancellationToken);
        if (!subValid)
        {
            return new ResultsData<int>(0, false, subError!);
        }

        var recipe = new Recipe
        {
            Name = request.Name.Trim(),
            Cost = request.Cost,
            FinalWeight = request.FinalWeight,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Category = RecipeMappingHelper.NormalizeCategory(request.Category),
            IsFeatured = request.IsFeatured,
            FixedCostsPercentage = request.FixedCostsPercentage,
            VariableCostsPercentage = request.VariableCostsPercentage,
            ProfitPercentage = request.ProfitPercentage < 0 ? 0 : request.ProfitPercentage,
            Yield = request.Yield > 0 ? request.Yield : 1m,
            CardFeePercentage = request.CardFeePercentage,
            PlatformFeePercentage = request.PlatformFeePercentage,
            SuggestedPrice = request.SuggestedPrice,
            SuggestedPlatformPrice = request.SuggestedPlatformPrice,
            FinalPrice = request.FinalPrice,
            ImageUrl = coverUrl,
            ImagePublicId = coverPublicId,
            ShowInCatalog = request.ShowInCatalog,
            IsSubRecipe = request.IsSubRecipe,
            Images = images,
            RecipeProducts = request.Ingredients?.Select(i => new RecipeProduct
            {
                ProductId = i.ProductId,
                Quantity = i.Quantity
            }).ToList() ?? new List<RecipeProduct>(),
            SubRecipes = request.SubRecipes?.Select((s, index) => new RecipeSubRecipe
            {
                SubRecipeId = s.SubRecipeId,
                Factor = s.Factor,
                SortOrder = index
            }).ToList() ?? new List<RecipeSubRecipe>()
        };

        var recipeId = await _repository.CreateRecipe(recipe, cancellationToken);
        return new ResultsData<int>(recipeId);
    }
}
