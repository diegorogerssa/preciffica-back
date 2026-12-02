namespace Domain.Entities;

public class GlobalSettings
{
    public int Id { get; set; }
    public decimal CompanyProfitPercentage { get; set; }  // % Lucro Empresa
    public decimal SalaryProfitPercentage { get; set; }   // % Lucro Salário (Pró-labore)
    public DateTime LastUpdated { get; set; }
}
