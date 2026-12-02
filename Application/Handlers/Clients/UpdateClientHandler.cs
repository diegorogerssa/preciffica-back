using Domain.Entities;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Clients;
using MediatR;

namespace Application.Handlers.Clients;

public class UpdateClientHandler : IRequestHandler<UpdateClientCommand, ResultsData<bool>>
{
    private readonly IClientRepository _repository;

    public UpdateClientHandler(IClientRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(UpdateClientCommand request, CancellationToken cancellationToken)
    {
        var client = new User
        {
            Id = request.Id,
            Name = request.Name,
            Nickname = request.Email // Store email in nickname for now
        };

        var success = await _repository.UpdateClient(client, cancellationToken);
        
        return success 
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Client not found");
    }
}
