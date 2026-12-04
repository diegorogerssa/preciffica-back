using Domain.Entities;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Clients;

namespace Application.Handlers.Clients;

public class UpdateClientHandler
{
    private readonly IClientRepository _repository;

    public UpdateClientHandler(IClientRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(UpdateClientCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return new ResultsData<bool>(false, false, "O nome do cliente é obrigatório.");
        if (string.IsNullOrWhiteSpace(request.Phone))
            return new ResultsData<bool>(false, false, "O telefone do cliente é obrigatório.");

        var client = new User
        {
            Id = request.Id,
            Name = request.Name.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            Phone = request.Phone.Trim(),
            Location = string.IsNullOrWhiteSpace(request.Location) ? null : request.Location.Trim()
        };

        var success = await _repository.UpdateClient(client, cancellationToken);

        return success
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Cliente não encontrado.");
    }
}
