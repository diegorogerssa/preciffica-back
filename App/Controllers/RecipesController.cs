using Application.Handlers.Recipes;
using Infrastructure.Commands.Recipes;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[ApiController]
[Route("api/recipes")]
public class RecipesController : ControllerBase
{
    private readonly GetRecipesHandler _getRecipes;
    private readonly CreateRecipeHandler _createRecipe;
    private readonly UpdateRecipeHandler _updateRecipe;
    private readonly DeleteRecipeHandler _deleteRecipe;
    private readonly CalculateRecipePricingHandler _calculatePricing;

    public RecipesController(
        GetRecipesHandler getRecipes,
        CreateRecipeHandler createRecipe,
        UpdateRecipeHandler updateRecipe,
        DeleteRecipeHandler deleteRecipe,
        CalculateRecipePricingHandler calculatePricing)
    {
        _getRecipes = getRecipes;
        _createRecipe = createRecipe;
        _updateRecipe = updateRecipe;
        _deleteRecipe = deleteRecipe;
        _calculatePricing = calculatePricing;
    }

    [HttpGet(Name = "GetRecipes")]
    public async Task<IActionResult> GetAllRecipes(CancellationToken cancellationToken)
    {
        var result = await _getRecipes.Handle(new GetRecipesCommand(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRecipe([FromBody] CreateRecipeCommand command, CancellationToken cancellationToken)
    {
        var result = await _createRecipe.Handle(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateRecipe(int id, [FromBody] UpdateRecipeCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var result = await _updateRecipe.Handle(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRecipe(int id, CancellationToken cancellationToken)
    {
        var result = await _deleteRecipe.Handle(new DeleteRecipeCommand { Id = id }, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpPost("calculate-pricing")]
    public async Task<IActionResult> CalculatePricing([FromBody] CalculateRecipePricingCommand command, CancellationToken cancellationToken)
    {
        var result = await _calculatePricing.Handle(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }
}
