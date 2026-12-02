using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Clients;

public class CreateClientCommand : IRequest<ResultsData<int>>
{
    public string Name { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }
    public string Location { get; set; }
}
