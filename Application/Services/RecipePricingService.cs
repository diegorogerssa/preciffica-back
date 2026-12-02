using Domain.Entities;
using Domain.Services;

namespace Application.Services;

public interface IRecipePricingService
{
    RecipePricingCalculation CalculatePricing(
        decimal ingredientsCost,
        decimal fixedCostsPercentage,
        decimal variableCostsPercentage,
        decimal companyProfitPercentage,
        decimal salaryProfitPercentage,
        decimal finalPrice = 0);
}

public class RecipePricingService : IRecipePricingService
{
    /// <summary>
    /// Calcula a precificação de uma receita seguindo as fórmulas:
    /// 1. Custo com Taxas = Custo Insumos * (1 + Taxas Internas)
    /// 2. Preço Sugerido = Custo com Taxas * (1 + Margem Lucro)
    /// 3. Lucro Empresa ($) = Preço Final * % Lucro Empresa
    /// 4. Lucro Salário ($) = Preço Final - Custo com Taxas - Lucro Empresa ($)
    /// </summary>
    public RecipePricingCalculation CalculatePricing(
        decimal ingredientsCost,
        decimal fixedCostsPercentage,
        decimal variableCostsPercentage,
        decimal companyProfitPercentage,
        decimal salaryProfitPercentage,
        decimal finalPrice = 0)
    {
        // Converter percentuais para decimais (ex: 10% = 0.10)
        var fixedCosts = fixedCostsPercentage / 100m;
        var variableCosts = variableCostsPercentage / 100m;
        var companyProfit = companyProfitPercentage / 100m;
        var salaryProfit = salaryProfitPercentage / 100m;

        // Taxas Internas = % Custos Fixos + % Custos Variáveis
        var internalTaxes = fixedCosts + variableCosts;

        // Margem Lucro = % Lucro Empresa + % Lucro Salário
        var profitMargin = companyProfit + salaryProfit;

        // 1. Custo com Taxas = Custo Insumos * (1 + Taxas Internas)
        var costWithTaxes = ingredientsCost * (1 + internalTaxes);

        // 2. Preço Sugerido = Custo com Taxas * (1 + Margem Lucro)
        var suggestedPrice = costWithTaxes * (1 + profitMargin);

        // Se não foi fornecido preço final, usar o sugerido
        var actualFinalPrice = finalPrice > 0 ? finalPrice : suggestedPrice;

        // 3. Lucro Empresa ($) = Preço Final * % Lucro Empresa
        var companyProfitAmount = actualFinalPrice * companyProfit;

        // 4. Lucro Salário ($) = Preço Final - Custo com Taxas - Lucro Empresa ($)
        var salaryProfitAmount = actualFinalPrice - costWithTaxes - companyProfitAmount;

        return new RecipePricingCalculation
        {
            IngredientsCost = ingredientsCost,
            InternalTaxes = internalTaxes * 100m,  // Retornar como percentual
            ProfitMargin = profitMargin * 100m,    // Retornar como percentual
            CostWithTaxes = costWithTaxes,
            SuggestedPrice = suggestedPrice,
            FinalPrice = actualFinalPrice,
            CompanyProfitAmount = companyProfitAmount,
            SalaryProfitAmount = salaryProfitAmount
        };
    }
}
