using Domain.Contracts.Common;
using Domain.Results;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Products;

public class BulkDeleteProductsHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public BulkDeleteProductsHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<BulkDeleteResultDto>> Handle(
        BulkDeleteRequest request,
        CancellationToken cancellationToken)
    {
        var requestedIds = (request?.Ids ?? new List<int>()).Where(id => id > 0).Distinct().ToList();
        if (requestedIds.Count == 0)
            return ResultsData<BulkDeleteResultDto>.Error("Selecione ao menos um ingrediente para excluir.");

        var ownerId = _currentUser.AccountId;
        var products = await _context.Products
            .Where(p => p.OwnerId == ownerId && requestedIds.Contains(p.Id))
            .ToListAsync(cancellationToken);

        var foundIds = products.Select(p => p.Id).ToHashSet();

        var linkedCounts = await _context.RecipeProducts
            .AsNoTracking()
            .Where(rp => rp.Recipe.OwnerId == ownerId && foundIds.Contains(rp.ProductId))
            .GroupBy(rp => rp.ProductId)
            .Select(g => new { ProductId = g.Key, RecipeCount = g.Select(x => x.RecipeId).Distinct().Count() })
            .ToDictionaryAsync(x => x.ProductId, x => x.RecipeCount, cancellationToken);

        var result = new BulkDeleteResultDto();
        var eligible = new List<Domain.Entities.Product>();

        foreach (var prod in products)
        {
            var count = linkedCounts.GetValueOrDefault(prod.Id, 0);
            if (count > 0)
            {
                result.SkippedItems.Add(new BulkDeleteSkippedItemDto
                {
                    Id = prod.Id,
                    Name = prod.Name,
                    Reason = count == 1 ? "Usado em 1 receita" : $"Usado em {count} receitas",
                });
                continue;
            }

            eligible.Add(prod);
        }

        if (eligible.Count > 0)
        {
            _context.Products.RemoveRange(eligible);
            await _context.SaveChangesAsync(cancellationToken);
            result.DeletedCount = eligible.Count;
        }

        var message = result.SkippedItems.Count == 0
            ? $"{result.DeletedCount} ingrediente(s) excluído(s) com sucesso."
            : $"{result.DeletedCount} excluído(s); {result.SkippedItems.Count} não puderam ser excluídos por uso em receitas.";

        return new ResultsData<BulkDeleteResultDto>(result, true, message);
    }
}
