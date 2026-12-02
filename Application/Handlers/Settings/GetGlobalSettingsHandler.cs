using Domain.Entities;
using Domain.Results;
using Infrastructure.Commands.Settings;
using Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Settings;

public class GetGlobalSettingsHandler : IRequestHandler<GetGlobalSettingsQuery, ResultsData<GlobalSettingsDto>>
{
    private readonly DataContext _context;

    public GetGlobalSettingsHandler(DataContext context)
    {
        _context = context;
    }

    public async Task<ResultsData<GlobalSettingsDto>> Handle(GetGlobalSettingsQuery request, CancellationToken cancellationToken)
    {
        var settings = await _context.GlobalSettings.FirstOrDefaultAsync(cancellationToken);

        // Se não existir, criar com valores padrão
        if (settings == null)
        {
            settings = new GlobalSettings
            {
                CompanyProfitPercentage = 15m,  // 15% padrão
                SalaryProfitPercentage = 15m,   // 15% padrão
                LastUpdated = DateTime.UtcNow
            };
            _context.GlobalSettings.Add(settings);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var dto = new GlobalSettingsDto
        {
            Id = settings.Id,
            CompanyProfitPercentage = settings.CompanyProfitPercentage,
            SalaryProfitPercentage = settings.SalaryProfitPercentage,
            LastUpdated = settings.LastUpdated
        };

        return new ResultsData<GlobalSettingsDto>(dto, true);
    }
}
