using Application.Handlers.Recipes;
using Domain.Results;
using Domain.Services;
using Infrastructure.Commands.Recipes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Authorize]
[Route("api/recipes")]
public class RecipesController : BaseApiController
{
    private readonly GetRecipesHandler _getRecipes;
    private readonly GetRecipeByIdHandler _getRecipeById;
    private readonly CreateRecipeHandler _createRecipe;
    private readonly UpdateRecipeHandler _updateRecipe;
    private readonly DeleteRecipeHandler _deleteRecipe;
    private readonly CalculateRecipePricingHandler _calculatePricing;
    private readonly IImageStorageService _imageStorage;
    private readonly ICurrentUserService _currentUser;

    public RecipesController(
        GetRecipesHandler getRecipes,
        GetRecipeByIdHandler getRecipeById,
        CreateRecipeHandler createRecipe,
        UpdateRecipeHandler updateRecipe,
        DeleteRecipeHandler deleteRecipe,
        CalculateRecipePricingHandler calculatePricing,
        IImageStorageService imageStorage,
        ICurrentUserService currentUser)
    {
        _getRecipes = getRecipes;
        _getRecipeById = getRecipeById;
        _createRecipe = createRecipe;
        _updateRecipe = updateRecipe;
        _deleteRecipe = deleteRecipe;
        _calculatePricing = calculatePricing;
        _imageStorage = imageStorage;
        _currentUser = currentUser;
    }

    [HttpGet(Name = "GetRecipes")]
    public async Task<IActionResult> GetAllRecipes(CancellationToken cancellationToken)
    {
        var result = await _getRecipes.Handle(new GetRecipesCommand(), cancellationToken);
        return FromResult(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetRecipeById(int id, CancellationToken cancellationToken)
    {
        var result = await _getRecipeById.Handle(new GetRecipeByIdCommand { Id = id }, cancellationToken);
        return FromResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRecipe([FromBody] CreateRecipeCommand command, CancellationToken cancellationToken)
    {
        var result = await _createRecipe.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateRecipe(int id, [FromBody] UpdateRecipeCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var result = await _updateRecipe.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRecipe(int id, CancellationToken cancellationToken)
    {
        var result = await _deleteRecipe.Handle(new DeleteRecipeCommand { Id = id }, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("calculate-pricing")]
    public async Task<IActionResult> CalculatePricing([FromBody] CalculateRecipePricingCommand command, CancellationToken cancellationToken)
    {
        var result = await _calculatePricing.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("upload-image")]
    public async Task<IActionResult> UploadImage(IFormFile file, CancellationToken cancellationToken)
    {
        var result = await ImageUploadHelper.UploadValidatedAsync(
            file,
            _imageStorage,
            _currentUser.AccountId,
            "recipes",
            cancellationToken);
        return FromResult(result);
    }
}
