using Domain.Contracts.Clients;
using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Clients;
namespace Application.Handlers.Clients;

public class GetClientsHandler
{
    private readonly IClientRepository _repository;

    public GetClientsHandler(IClientRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<ClientDto>>> Handle(GetClientsCommand request, CancellationToken cancellationToken)
    {
        var clients = await _repository.GetAllClients(cancellationToken);
        return new ResultsData<List<ClientDto>>(clients);
    }
}
