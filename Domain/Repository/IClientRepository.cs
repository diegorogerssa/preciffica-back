using Domain.Contracts.Clients;
using Domain.Entities;

namespace Domain.Repository;

public interface IClientRepository
{
    Task<List<ClientDto>> GetAllClients(CancellationToken cancellationToken);
    Task<ClientDto?> GetClientById(int id, CancellationToken cancellationToken);
    Task<int> CreateClient(User client, CancellationToken cancellationToken);
    Task<bool> UpdateClient(User client, CancellationToken cancellationToken);
    Task<bool> DeleteClient(int id, CancellationToken cancellationToken);
    Task<bool> HasOrders(int clientId, CancellationToken cancellationToken);
    Task<int> CountLinkedOrders(int clientId, CancellationToken cancellationToken);
}
