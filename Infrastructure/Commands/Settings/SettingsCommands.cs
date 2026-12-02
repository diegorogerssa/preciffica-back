using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Settings;

public class GetGlobalSettingsQuery : IRequest<ResultsData<GlobalSettingsDto>>
{
}

public class UpdateGlobalSettingsCommand : IRequest<ResultsData<bool>>
{
    public decimal CompanyProfitPercentage { get; set; }
    public decimal SalaryProfitPercentage { get; set; }
}

public class GlobalSettingsDto
{
    public int Id { get; set; }
    public decimal CompanyProfitPercentage { get; set; }
    public decimal SalaryProfitPercentage { get; set; }
    public DateTime LastUpdated { get; set; }
}
