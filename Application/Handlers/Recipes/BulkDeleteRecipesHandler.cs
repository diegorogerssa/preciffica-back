using Domain.Contracts.Common;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Recipes;

public class BulkDeleteRecipesHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IImageStorageService _imageStorage;

    public BulkDeleteRecipesHandler(
        DataContext context,
        ICurrentUserService currentUser,
        IImageStorageService imageStorage)
    {
        _context = context;
        _currentUser = currentUser;
        _imageStorage = imageStorage;
    }

    public async Task<ResultsData<BulkDeleteResultDto>> Handle(
        BulkDeleteRequest request,
        CancellationToken cancellationToken)
    {
        var requestedIds = (request?.Ids ?? new List<int>()).Where(id => id > 0).Distinct().ToList();
        if (requestedIds.Count == 0)
            return ResultsData<BulkDeleteResultDto>.Error("Selecione ao menos uma receita para excluir.");

        var ownerId = _currentUser.AccountId;
        var recipes = await _context.Recipes
            .Include(r => r.Images)
            .Where(r => r.OwnerId == ownerId && requestedIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        var foundIds = recipes.Select(r => r.Id).ToHashSet();

        var directOrderCounts = await _context.Orders
            .AsNoTracking()
            .Where(o => o.OwnerId == ownerId && foundIds.Contains(o.RecipeId))
            .Select(o => new { o.Id, o.RecipeId })
            .ToListAsync(cancellationToken);

        var itemOrderLinks = await _context.OrderItems
            .AsNoTracking()
            .Where(oi => oi.Order.OwnerId == ownerId && foundIds.Contains(oi.RecipeId))
            .Select(oi => new { oi.OrderId, oi.RecipeId })
            .ToListAsync(cancellationToken);

        var ordersByRecipe = new Dictionary<int, HashSet<int>>();
        foreach (var d in directOrderCounts)
        {
            if (!ordersByRecipe.TryGetValue(d.RecipeId, out var set))
            {
                set = new HashSet<int>();
                ordersByRecipe[d.RecipeId] = set;
            }
            set.Add(d.Id);
        }
        foreach (var item in itemOrderLinks)
        {
            if (!ordersByRecipe.TryGetValue(item.RecipeId, out var set))
            {
                set = new HashSet<int>();
                ordersByRecipe[item.RecipeId] = set;
            }
            set.Add(item.OrderId);
        }

        var usedAsSubRecipeLinks = await _context.RecipeSubRecipes
            .AsNoTracking()
            .Where(sr => sr.ParentRecipe.OwnerId == ownerId && foundIds.Contains(sr.SubRecipeId))
            .Select(sr => new { sr.SubRecipeId, ParentName = sr.ParentRecipe.Name, sr.ParentRecipeId })
            .ToListAsync(cancellationToken);

        var parentNamesBySubRecipe = usedAsSubRecipeLinks
            .GroupBy(x => x.SubRecipeId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.ParentName).Distinct().ToList());

        var result = new BulkDeleteResultDto();
        var eligible = new List<Domain.Entities.Recipe>();
        var deletedIds = new HashSet<int>();
        var publicIdsToDelete = new List<string>();

        foreach (var recipe in recipes)
        {
            var linkedCount = ordersByRecipe.TryGetValue(recipe.Id, out var orderSet) ? orderSet.Count : 0;
            if (linkedCount > 0)
            {
                result.SkippedItems.Add(new BulkDeleteSkippedItemDto
                {
                    Id = recipe.Id,
                    Name = recipe.Name,
                    Reason = linkedCount == 1
                        ? "Vinculada a 1 pedido (oculte da vitrine se não quiser mais vendê-la)"
                        : $"Vinculada a {linkedCount} pedidos (oculte da vitrine se não quiser mais vendê-la)",
                });
                continue;
            }

            if (parentNamesBySubRecipe.TryGetValue(recipe.Id, out var parentNames) && parentNames.Count > 0)
            {
                result.SkippedItems.Add(new BulkDeleteSkippedItemDto
                {
                    Id = recipe.Id,
                    Name = recipe.Name,
                    Reason = $"Usada como sub-receita em: {string.Join(", ", parentNames)}",
                });
                continue;
            }

            eligible.Add(recipe);
            deletedIds.Add(recipe.Id);
            publicIdsToDelete.AddRange(
                recipe.Images.Select(i => i.PublicId)
                    .Append(recipe.ImagePublicId ?? string.Empty)
                    .Where(pid => !string.IsNullOrWhiteSpace(pid)));
        }

        if (eligible.Count > 0)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == ownerId && a.StoreBannerRecipeId.HasValue, cancellationToken);
            if (account?.StoreBannerRecipeId != null && deletedIds.Contains(account.StoreBannerRecipeId.Value))
            {
                account.StoreBannerRecipeId = null;
            }

            _context.Recipes.RemoveRange(eligible);
            await _context.SaveChangesAsync(cancellationToken);
            result.DeletedCount = eligible.Count;

            foreach (var publicId in publicIdsToDelete.Distinct(StringComparer.Ordinal))
            {
                await _imageStorage.DeleteImageAsync(publicId, cancellationToken);
            }
        }

        var message = result.SkippedItems.Count == 0
            ? $"{result.DeletedCount} receita(s) excluída(s) com sucesso."
            : $"{result.DeletedCount} excluída(s); {result.SkippedItems.Count} não puderam ser excluídas por possuírem vínculos.";

        return new ResultsData<BulkDeleteResultDto>(result, true, message);
    }
}
