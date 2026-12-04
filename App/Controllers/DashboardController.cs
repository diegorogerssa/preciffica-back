using Application.Handlers.Dashboard;
using Infrastructure.Commands.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Authorize]
[Route("api/dashboard")]
public class DashboardController : BaseApiController
{
    private readonly GetDashboardSummaryHandler _getSummary;
    private readonly GetFinancialPerformanceHandler _getFinancial;
    private readonly GetTopSellingProductsHandler _getTopProducts;

    public DashboardController(
        GetDashboardSummaryHandler getSummary,
        GetFinancialPerformanceHandler getFinancial,
        GetTopSellingProductsHandler getTopProducts)
    {
        _getSummary = getSummary;
        _getFinancial = getFinancial;
        _getTopProducts = getTopProducts;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] int? days, CancellationToken cancellationToken)
    {
        var result = await _getSummary.Handle(new GetDashboardSummaryCommand { Days = days }, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("financial")]
    public async Task<IActionResult> GetFinancialPerformance([FromQuery] int days = 7, CancellationToken cancellationToken = default)
    {
        var result = await _getFinancial.Handle(new GetFinancialPerformanceCommand { Days = days }, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("top-products")]
    public async Task<IActionResult> GetTopSellingProducts([FromQuery] int? days, CancellationToken cancellationToken)
    {
        var result = await _getTopProducts.Handle(new GetTopSellingProductsCommand { Days = days }, cancellationToken);
        return FromResult(result);
    }
}
