using Domain.Entities;
using Domain.Results;
using Domain.Services;
using Infrastructure.Commands.Settings;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Settings;

public class GetGlobalSettingsHandler
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public GetGlobalSettingsHandler(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<ResultsData<GlobalSettingsDto>> Handle(GetGlobalSettingsQuery request, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var settings = await _context.GlobalSettings
            .FirstOrDefaultAsync(s => s.OwnerId == ownerId, cancellationToken);

        if (settings == null)
        {
            settings = new GlobalSettings
            {
                OwnerId = ownerId,
                DefaultProfitPercentage = 100m,
                DefaultYield = 1m,
                DefaultCardFeePercentage = 2m,
                DefaultPlatformFeePercentage = 12m,
                CompanyProfitPercentage = 10m,
                SalaryProfitPercentage = 90m,
                AutoRecalculateRecipeCost = false,
                LastUpdated = DateTime.UtcNow
            };
            _context.GlobalSettings.Add(settings);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var dto = new GlobalSettingsDto
        {
            Id = settings.Id,
            DefaultProfitPercentage = settings.DefaultProfitPercentage,
            DefaultYield = settings.DefaultYield > 0 ? settings.DefaultYield : 1m,
            DefaultCardFeePercentage = settings.DefaultCardFeePercentage,
            DefaultPlatformFeePercentage = settings.DefaultPlatformFeePercentage,
            CompanyProfitPercentage = settings.CompanyProfitPercentage,
            SalaryProfitPercentage = settings.SalaryProfitPercentage,
            AutoRecalculateRecipeCost = settings.AutoRecalculateRecipeCost,
            LastUpdated = settings.LastUpdated
        };

        return new ResultsData<GlobalSettingsDto>(dto, true);
    }
}
