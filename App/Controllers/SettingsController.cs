using Application.Handlers.Settings;
using Domain.Results;
using Infrastructure.Commands.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Authorize]
[Route("api/[controller]")]
public class SettingsController : BaseApiController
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
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        var result = await _getSettings.Handle(new GetGlobalSettingsQuery(), cancellationToken);
        return FromResult(result);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateSettings(
        [FromBody] UpdateGlobalSettingsCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _updateSettings.Handle(command, cancellationToken);
        return FromResult(result);
    }
}
