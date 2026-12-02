namespace Domain.Services;

public class RecipePricingCalculation
{
    public decimal IngredientsCost { get; set; }
    public decimal InternalTaxes { get; set; }          // % Custos Fixos + % Custos Variáveis
    public decimal ProfitMargin { get; set; }           // % Lucro Empresa + % Lucro Salário
    public decimal CostWithTaxes { get; set; }
    public decimal SuggestedPrice { get; set; }
    public decimal FinalPrice { get; set; }
    public decimal CompanyProfitAmount { get; set; }
    public decimal SalaryProfitAmount { get; set; }
}
