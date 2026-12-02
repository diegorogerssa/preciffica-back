using Domain.Results;
using Infrastructure.Commands.Settings;
using Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Handlers.Settings;

public class UpdateGlobalSettingsHandler : IRequestHandler<UpdateGlobalSettingsCommand, ResultsData<bool>>
{
    private readonly DataContext _context;

    public UpdateGlobalSettingsHandler(DataContext context)
    {
        _context = context;
    }

    public async Task<ResultsData<bool>> Handle(UpdateGlobalSettingsCommand request, CancellationToken cancellationToken)
    {
        var settings = await _context.GlobalSettings.FirstOrDefaultAsync(cancellationToken);

        if (settings == null)
        {
            return new ResultsData<bool>(false, false, "Configurações não encontradas");
        }

        settings.CompanyProfitPercentage = request.CompanyProfitPercentage;
        settings.SalaryProfitPercentage = request.SalaryProfitPercentage;
        settings.LastUpdated = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return new ResultsData<bool>(true, true, "Configurações atualizadas com sucesso");
    }
}
