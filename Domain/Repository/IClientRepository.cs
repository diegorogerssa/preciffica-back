using Domain.Contracts.Clients;
using Domain.Entities;

namespace Domain.Repository;

public interface IClientRepository
{
    Task<List<ClientDto>> GetAllClients(CancellationToken cancellationToken);
    Task<int> CreateClient(User client, CancellationToken cancellationToken);
    Task<bool> UpdateClient(User client, CancellationToken cancellationToken);
    Task<bool> DeleteClient(int id, CancellationToken cancellationToken);
}
