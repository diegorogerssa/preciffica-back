using Domain.Contracts.Clients;
using Domain.Repository;
using Domain.Results;

namespace Application.Handlers.Clients;

public class GetClientByIdHandler
{
    private readonly IClientRepository _repository;

    public GetClientByIdHandler(IClientRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<ClientDto>> Handle(int id, CancellationToken cancellationToken)
    {
        var client = await _repository.GetClientById(id, cancellationToken);
        if (client == null)
        {
            return new ResultsData<ClientDto>(null!, false, "Cliente não encontrado.");
        }

        return new ResultsData<ClientDto>(client, true);
    }
}
