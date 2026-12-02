using Domain.Entities;
using Domain.Results;
using Infrastructure.Commands.Dashboard;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly IMediator _mediator;

    public DashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var query = new GetDashboardSummaryCommand();
        var result = await _mediator.Send(query, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpGet("financial")]
    public async Task<IActionResult> GetFinancialPerformance(CancellationToken cancellationToken)
    {
        var query = new GetFinancialPerformanceCommand();
        var result = await _mediator.Send(query, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpGet("top-products")]
    public async Task<IActionResult> GetTopSellingProducts(CancellationToken cancellationToken)
    {
        var query = new GetTopSellingProductsCommand();
        var result = await _mediator.Send(query, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }
}
