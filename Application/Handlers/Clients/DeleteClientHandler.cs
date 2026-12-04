using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Clients;

namespace Application.Handlers.Clients;

public class DeleteClientHandler
{
    private readonly IClientRepository _repository;

    public DeleteClientHandler(IClientRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(DeleteClientCommand request, CancellationToken cancellationToken)
    {
        var hasOrders = await _repository.HasOrders(request.Id, cancellationToken);
        if (hasOrders)
        {
            return new ResultsData<bool>(
                false,
                false,
                "Não é possível excluir este cliente pois ele possui pedidos vinculados.");
        }

        var success = await _repository.DeleteClient(request.Id, cancellationToken);

        return success
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Cliente não encontrado.");
    }
}
