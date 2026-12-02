using Domain.Entities;
using Domain.Results;
using MediatR;
using Domain.Contracts.Clients;

namespace Infrastructure.Commands.Clients;

public class GetClientsCommand : IRequest<ResultsData<List<ClientDto>>>
{
    
}
