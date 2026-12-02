using Application.Handlers.Clients;
using Infrastructure.Commands.Clients;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[ApiController]
[Route("api/clients")]
public class ClientsController : ControllerBase
{
    private readonly GetClientsHandler _getClients;
    private readonly CreateClientHandler _createClient;
    private readonly UpdateClientHandler _updateClient;
    private readonly DeleteClientHandler _deleteClient;

    public ClientsController(
        GetClientsHandler getClients,
        CreateClientHandler createClient,
        UpdateClientHandler updateClient,
        DeleteClientHandler deleteClient)
    {
        _getClients = getClients;
        _createClient = createClient;
        _updateClient = updateClient;
        _deleteClient = deleteClient;
    }

    [HttpGet(Name = "GetClients")]
    public async Task<IActionResult> GetAllClients(CancellationToken cancellationToken)
    {
        var result = await _getClients.Handle(new GetClientsCommand(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpPost]
    public async Task<IActionResult> CreateClient([FromBody] CreateClientCommand command, CancellationToken cancellationToken)
    {
        var result = await _createClient.Handle(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateClient(int id, [FromBody] UpdateClientCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var result = await _updateClient.Handle(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteClient(int id, CancellationToken cancellationToken)
    {
        var result = await _deleteClient.Handle(new DeleteClientCommand { Id = id }, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }
}
