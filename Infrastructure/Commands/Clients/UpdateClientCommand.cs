using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Clients;

public class UpdateClientCommand : IRequest<ResultsData<bool>>
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }
    public string Location { get; set; }
}
