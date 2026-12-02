using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Clients;
using MediatR;

namespace Application.Handlers.Clients;

public class DeleteClientHandler : IRequestHandler<DeleteClientCommand, ResultsData<bool>>
{
    private readonly IClientRepository _repository;

    public DeleteClientHandler(IClientRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(DeleteClientCommand request, CancellationToken cancellationToken)
    {
        var success = await _repository.DeleteClient(request.Id, cancellationToken);
        
        return success 
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Client not found");
    }
}
