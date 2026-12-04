using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Commands.Settings;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Settings;

public class UpdateGlobalSettingsHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public UpdateGlobalSettingsHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<bool>> Handle(UpdateGlobalSettingsCommand request, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var settings = await _context.GlobalSettings
            .FirstOrDefaultAsync(s => s.OwnerId == ownerId, cancellationToken);

        if (settings == null)
        {
            settings = new GlobalSettings
            {
                OwnerId = ownerId,
                CompanyProfitPercentage = request.CompanyProfitPercentage,
                SalaryProfitPercentage = request.SalaryProfitPercentage,
                AutoRecalculateRecipeCost = request.AutoRecalculateRecipeCost ?? false,
                LastUpdated = DateTime.UtcNow
            };
            _context.GlobalSettings.Add(settings);
        }
        else
        {
            settings.CompanyProfitPercentage = request.CompanyProfitPercentage;
            settings.SalaryProfitPercentage = request.SalaryProfitPercentage;
            if (request.AutoRecalculateRecipeCost.HasValue)
            {
                settings.AutoRecalculateRecipeCost = request.AutoRecalculateRecipeCost.Value;
            }
            settings.LastUpdated = DateTime.UtcNow;
        }

        if (settings.AutoRecalculateRecipeCost)
        {
            var totalProfitPct = settings.CompanyProfitPercentage + settings.SalaryProfitPercentage;
            var recipes = await _context.Recipes
                .Where(r => r.OwnerId == ownerId)
                .Include(r => r.RecipeProducts)
                .ThenInclude(rp => rp.Product)
                .ToListAsync(cancellationToken);

            foreach (var recipe in recipes)
            {
                if (recipe.RecipeProducts.Count == 0) continue;

                var newBaseCost = Math.Round(recipe.RecipeProducts.Sum(rp =>
                    rp.Product != null && rp.Product.PackageQuantity > 0
                        ? (rp.Product.Price / rp.Product.PackageQuantity) * rp.Quantity
                        : 0m), 2);

                recipe.Cost = newBaseCost;
                var costWithTaxes = newBaseCost * (1m + (recipe.FixedCostsPercentage + recipe.VariableCostsPercentage) / 100m);
                var directDenom = 1m - (totalProfitPct + recipe.CardFeePercentage) / 100m;
                var platformDenom = 1m - (totalProfitPct + recipe.CardFeePercentage + recipe.PlatformFeePercentage) / 100m;
                recipe.SuggestedPrice = directDenom > 0 ? Math.Round(costWithTaxes / directDenom, 2) : 0m;
                recipe.SuggestedPlatformPrice = platformDenom > 0 ? Math.Round(costWithTaxes / platformDenom, 2) : 0m;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new ResultsData<bool>(true, true, "Configurações atualizadas com sucesso");
    }
}
