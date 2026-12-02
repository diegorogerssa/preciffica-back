using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Clients;
using MediatR;

namespace Application.Handlers.Clients;

public class CreateClientHandler : IRequestHandler<CreateClientCommand, ResultsData<int>>
{
    private readonly IClientRepository _repository;

    public CreateClientHandler(IClientRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<int>> Handle(CreateClientCommand request, CancellationToken cancellationToken)
    {
        var client = new User
        {
            Name = request.Name,
            IsAdmin = false,
            Password = "default123" // TODO: Implement proper password handling
        };

        var id = await _repository.CreateClient(client, cancellationToken);
        
        return new ResultsData<int>(id, true);
    }
}
