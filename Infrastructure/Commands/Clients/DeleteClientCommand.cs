using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Clients;

public class DeleteClientCommand : IRequest<ResultsData<bool>>
{
    public int Id { get; set; }
}
