using Application.Handlers.Clients;
using Application.Handlers.Orders;
using Infrastructure.Commands.Clients;
using Infrastructure.Commands.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Authorize]
[Route("api/clients")]
public class ClientsController : BaseApiController
{
    private readonly GetClientsHandler _getClients;
    private readonly GetClientByIdHandler _getClientById;
    private readonly CreateClientHandler _createClient;
    private readonly UpdateClientHandler _updateClient;
    private readonly DeleteClientHandler _deleteClient;
    private readonly GetOrdersHandler _getOrders;

    public ClientsController(
        GetClientsHandler getClients,
        GetClientByIdHandler getClientById,
        CreateClientHandler createClient,
        UpdateClientHandler updateClient,
        DeleteClientHandler deleteClient,
        GetOrdersHandler getOrders)
    {
        _getClients = getClients;
        _getClientById = getClientById;
        _createClient = createClient;
        _updateClient = updateClient;
        _deleteClient = deleteClient;
        _getOrders = getOrders;
    }

    [HttpGet(Name = "GetClients")]
    public async Task<IActionResult> GetAllClients(CancellationToken cancellationToken)
    {
        var result = await _getClients.Handle(new GetClientsCommand(), cancellationToken);
        return FromResult(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetClientById(int id, CancellationToken cancellationToken)
    {
        var result = await _getClientById.Handle(id, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("{id}/orders")]
    public async Task<IActionResult> GetClientOrders(int id, CancellationToken cancellationToken)
    {
        var result = await _getOrders.Handle(new GetOrdersCommand { ClientId = id }, cancellationToken);
        return FromResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateClient([FromBody] CreateClientCommand command, CancellationToken cancellationToken)
    {
        var result = await _createClient.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateClient(int id, [FromBody] UpdateClientCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var result = await _updateClient.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteClient(int id, CancellationToken cancellationToken)
    {
        var result = await _deleteClient.Handle(new DeleteClientCommand { Id = id }, cancellationToken);
        return FromResult(result);
    }
}
