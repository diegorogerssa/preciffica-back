namespace Domain.Entities;

public class GlobalSettings
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public decimal CompanyProfitPercentage { get; set; }  // % Lucro Empresa
    public decimal SalaryProfitPercentage { get; set; }   // % Lucro Salário (Pró-labore)
    public bool AutoRecalculateRecipeCost { get; set; }   // Recalcular custo de receitas ao atualizar preço de insumo
    public DateTime LastUpdated { get; set; }

    public Account Owner { get; set; } = null!;
}
