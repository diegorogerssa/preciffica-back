using Domain.Entities;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Clients;

namespace Application.Handlers.Clients;

public class CreateClientHandler
{
    private readonly IClientRepository _repository;

    public CreateClientHandler(IClientRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<int>> Handle(CreateClientCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return new ResultsData<int>(0, false, "O nome do cliente é obrigatório.");
        if (string.IsNullOrWhiteSpace(request.Phone))
            return new ResultsData<int>(0, false, "O telefone do cliente é obrigatório.");

        var client = new User
        {
            Name = request.Name.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            Phone = request.Phone.Trim(),
            Location = string.IsNullOrWhiteSpace(request.Location) ? null : request.Location.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsAdmin = false,
            Password = "default123"
        };

        var id = await _repository.CreateClient(client, cancellationToken);
        return new ResultsData<int>(id, true);
    }
}
