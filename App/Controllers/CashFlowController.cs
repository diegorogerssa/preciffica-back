using Application.Handlers.CashFlow;
using Domain.Contracts.CashFlow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Authorize]
[Route("api/cash-flow")]
public class CashFlowController : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> GetEntries(
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] string? type,
        [FromQuery] string? search,
        [FromServices] GetCashFlowEntriesHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(year, month, type, search, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        [FromQuery] int? year,
        [FromServices] GetCashFlowSummaryHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(year, cancellationToken);
        return FromResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateEntry(
        [FromBody] SaveCashFlowEntryRequest request,
        [FromServices] CreateCashFlowEntryHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(request, cancellationToken);
        return FromResult(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateEntry(
        int id,
        [FromBody] SaveCashFlowEntryRequest request,
        [FromServices] UpdateCashFlowEntryHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(id, request, cancellationToken);
        return FromResult(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEntry(
        int id,
        [FromServices] DeleteCashFlowEntryHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(id, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("bulk-import")]
    public async Task<IActionResult> BulkImport(
        [FromBody] BulkImportCashFlowRequest request,
        [FromServices] BulkImportCashFlowHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.Handle(request, cancellationToken);
        return FromResult(result);
    }
}
