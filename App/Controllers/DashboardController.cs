using Application.Handlers.Dashboard;
using Infrastructure.Commands.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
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
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var result = await _getSummary.Handle(new GetDashboardSummaryCommand(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpGet("financial")]
    public async Task<IActionResult> GetFinancialPerformance(CancellationToken cancellationToken)
    {
        var result = await _getFinancial.Handle(new GetFinancialPerformanceCommand(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpGet("top-products")]
    public async Task<IActionResult> GetTopSellingProducts(CancellationToken cancellationToken)
    {
        var result = await _getTopProducts.Handle(new GetTopSellingProductsCommand(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }
}
