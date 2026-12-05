using Domain.Results;
namespace Infrastructure.Commands.Settings;

public class GetGlobalSettingsQuery
{
}

public class UpdateGlobalSettingsCommand
{
    public decimal? DefaultProfitPercentage { get; set; }
    public decimal? DefaultYield { get; set; }
    public decimal? DefaultCardFeePercentage { get; set; }
    public decimal? DefaultPlatformFeePercentage { get; set; }
    public decimal CompanyProfitPercentage { get; set; }
    public decimal SalaryProfitPercentage { get; set; }
    public bool? AutoRecalculateRecipeCost { get; set; }
}

public class GlobalSettingsDto
{
    public int Id { get; set; }
    public decimal DefaultProfitPercentage { get; set; }
    public decimal DefaultYield { get; set; }
    public decimal DefaultCardFeePercentage { get; set; }
    public decimal DefaultPlatformFeePercentage { get; set; }
    public decimal CompanyProfitPercentage { get; set; }
    public decimal SalaryProfitPercentage { get; set; }
    public bool AutoRecalculateRecipeCost { get; set; }
    public DateTime LastUpdated { get; set; }
}
