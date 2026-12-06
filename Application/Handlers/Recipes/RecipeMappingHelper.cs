using Domain.Entities;
using Infrastructure.Commands.Recipes;

namespace Application.Handlers.Recipes;

internal static class RecipeMappingHelper
{
    public const int MaxImagesPerRecipe = 5;
    public const int MaxCategoryLength = 60;

    public static string? NormalizeCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category)) return null;
        var trimmed = category.Trim();
        return trimmed.Length <= MaxCategoryLength ? trimmed : trimmed[..MaxCategoryLength];
    }

    public static (bool IsValid, string? Error, List<RecipeImage> Images, string? CoverUrl, string? CoverPublicId) BuildRecipeImages(
        List<RecipeImageInput>? requestedImages,
        string? legacyImageUrl,
        string? legacyImagePublicId,
        int recipeId = 0)
    {
        var validInputs = requestedImages?
            .Where(img => !string.IsNullOrWhiteSpace(img.Url))
            .OrderBy(img => img.SortOrder)
            .ToList() ?? new List<RecipeImageInput>();

        if (validInputs.Count > MaxImagesPerRecipe)
        {
            return (false, $"É permitido enviar no máximo {MaxImagesPerRecipe} fotos por receita.", new List<RecipeImage>(), null, null);
        }

        if (validInputs.Count == 0 && !string.IsNullOrWhiteSpace(legacyImageUrl))
        {
            validInputs.Add(new RecipeImageInput
            {
                Url = legacyImageUrl.Trim(),
                PublicId = legacyImagePublicId?.Trim() ?? string.Empty,
                SortOrder = 0
            });
        }

        var entities = validInputs.Select((img, index) => new RecipeImage
        {
            RecipeId = recipeId,
            Url = img.Url.Trim(),
            PublicId = img.PublicId?.Trim() ?? string.Empty,
            SortOrder = index,
            CreatedAt = DateTime.UtcNow
        }).ToList();

        var cover = entities.FirstOrDefault();
        return (true, null, entities, cover?.Url, string.IsNullOrWhiteSpace(cover?.PublicId) ? null : cover.PublicId);
    }
}
