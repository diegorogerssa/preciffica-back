using Domain.Results;
using Infrastructure.Commands.Settings;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SettingsController : ControllerBase
{
    private readonly IMediator _mediator;

    public SettingsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ResultsData<GlobalSettingsDto>> GetSettings(CancellationToken cancellationToken)
    {
        var query = new GetGlobalSettingsQuery();
        return await _mediator.Send(query, cancellationToken);
    }

    [HttpPut]
    public async Task<ResultsData<bool>> UpdateSettings(
        [FromBody] UpdateGlobalSettingsCommand command,
        CancellationToken cancellationToken)
    {
        return await _mediator.Send(command, cancellationToken);
    }
}
