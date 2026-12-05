namespace Domain.Entities;

public class GlobalSettings
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public decimal DefaultProfitPercentage { get; set; } = 100m; // % Lucro Geral padrão (markup sobre custo com impostos)
    public decimal DefaultYield { get; set; } = 1m;              // Rendimento padrão para novas receitas
    public decimal DefaultCardFeePercentage { get; set; } = 2m;  // % Taxa de Cartão padrão para novas receitas
    public decimal DefaultPlatformFeePercentage { get; set; } = 12m; // % Taxa Plataforma/iFood padrão para novas receitas
    public decimal CompanyProfitPercentage { get; set; }  // % Divisão Lucro Empresa (soma 100% com Salário)
    public decimal SalaryProfitPercentage { get; set; }   // % Divisão Lucro Salário / Pró-labore (soma 100% com Empresa)
    public bool AutoRecalculateRecipeCost { get; set; }   // Recalcular custo de receitas ao atualizar preço de insumo
    public DateTime LastUpdated { get; set; }

    public Account Owner { get; set; } = null!;
}
