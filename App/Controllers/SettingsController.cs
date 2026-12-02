using Application.Handlers.Settings;
using Domain.Results;
using Infrastructure.Commands.Settings;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SettingsController : ControllerBase
{
    private readonly GetGlobalSettingsHandler _getSettings;
    private readonly UpdateGlobalSettingsHandler _updateSettings;

    public SettingsController(
        GetGlobalSettingsHandler getSettings,
        UpdateGlobalSettingsHandler updateSettings)
    {
        _getSettings = getSettings;
        _updateSettings = updateSettings;
    }

    [HttpGet]
    public async Task<ResultsData<GlobalSettingsDto>> GetSettings(CancellationToken cancellationToken)
    {
        return await _getSettings.Handle(new GetGlobalSettingsQuery(), cancellationToken);
    }

    [HttpPut]
    public async Task<ResultsData<bool>> UpdateSettings(
        [FromBody] UpdateGlobalSettingsCommand command,
        CancellationToken cancellationToken)
    {
        return await _updateSettings.Handle(command, cancellationToken);
    }
}
