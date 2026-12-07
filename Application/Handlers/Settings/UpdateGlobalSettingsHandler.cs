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
        var splitSum = request.CompanyProfitPercentage + request.SalaryProfitPercentage;
        if (request.CompanyProfitPercentage < 0 || request.SalaryProfitPercentage < 0 || Math.Abs(splitSum - 100m) > 0.01m)
        {
            return new ResultsData<bool>(false, false, "A soma de Lucro Empresa (%) e Lucro Salário (%) deve ser exatamente 100%.");
        }

        if (request.DefaultProfitPercentage.HasValue && request.DefaultProfitPercentage.Value < 0)
        {
            return new ResultsData<bool>(false, false, "O Lucro Geral Padrão (%) não pode ser negativo.");
        }
        if (request.DefaultProfitPercentage.HasValue && request.DefaultProfitPercentage.Value > 10_000m)
        {
            return new ResultsData<bool>(false, false, "O Lucro Geral Padrão (%) não pode ultrapassar 10.000%.");
        }

        if (request.DefaultYield.HasValue && request.DefaultYield.Value < 1)
        {
            return new ResultsData<bool>(false, false, "O Rendimento Padrão deve ser maior ou igual a 1.");
        }
        if (request.DefaultYield.HasValue && request.DefaultYield.Value > 1_000_000m)
        {
            return new ResultsData<bool>(false, false, "O Rendimento Padrão não pode ultrapassar 1.000.000.");
        }

        if (request.DefaultCardFeePercentage.HasValue && (request.DefaultCardFeePercentage.Value < 0 || request.DefaultCardFeePercentage.Value >= 100))
        {
            return new ResultsData<bool>(false, false, "A Taxa de Cartão Padrão (%) deve estar entre 0% e 99,99%.");
        }

        if (request.DefaultPlatformFeePercentage.HasValue && (request.DefaultPlatformFeePercentage.Value < 0 || request.DefaultPlatformFeePercentage.Value >= 100))
        {
            return new ResultsData<bool>(false, false, "A Taxa de Plataforma / iFood Padrão (%) deve estar entre 0% e 99,99%.");
        }

        var settings = await _context.GlobalSettings
            .FirstOrDefaultAsync(s => s.OwnerId == ownerId, cancellationToken);

        if (settings == null)
        {
            settings = new GlobalSettings
            {
                OwnerId = ownerId,
                DefaultProfitPercentage = request.DefaultProfitPercentage ?? 100m,
                DefaultYield = request.DefaultYield ?? 1m,
                DefaultCardFeePercentage = request.DefaultCardFeePercentage ?? 2m,
                DefaultPlatformFeePercentage = request.DefaultPlatformFeePercentage ?? 12m,
                CompanyProfitPercentage = request.CompanyProfitPercentage,
                SalaryProfitPercentage = request.SalaryProfitPercentage,
                AutoRecalculateRecipeCost = request.AutoRecalculateRecipeCost ?? false,
                LastUpdated = DateTime.UtcNow
            };
            _context.GlobalSettings.Add(settings);
        }
        else
        {
            if (request.DefaultProfitPercentage.HasValue)
            {
                settings.DefaultProfitPercentage = request.DefaultProfitPercentage.Value;
            }
            if (request.DefaultYield.HasValue)
            {
                settings.DefaultYield = request.DefaultYield.Value;
            }
            if (request.DefaultCardFeePercentage.HasValue)
            {
                settings.DefaultCardFeePercentage = request.DefaultCardFeePercentage.Value;
            }
            if (request.DefaultPlatformFeePercentage.HasValue)
            {
                settings.DefaultPlatformFeePercentage = request.DefaultPlatformFeePercentage.Value;
            }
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
                var safeYield = recipe.Yield > 0 ? recipe.Yield : 1m;
                var unitBaseSale = (costWithTaxes * (1m + recipe.ProfitPercentage / 100m)) / safeYield;
                var directDenom = 1m - recipe.CardFeePercentage / 100m;
                var platformDenom = 1m - recipe.PlatformFeePercentage / 100m;
                recipe.SuggestedPrice = directDenom > 0 ? Math.Round(unitBaseSale / directDenom, 2) : 0m;
                recipe.SuggestedPlatformPrice = platformDenom > 0 ? Math.Round(unitBaseSale / platformDenom, 2) : 0m;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new ResultsData<bool>(true, true, "Configurações atualizadas com sucesso");
    }
}
