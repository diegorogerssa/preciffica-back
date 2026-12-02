using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Orders;

public class DeleteOrderCommand : IRequest<ResultsData<bool>>
{
    public int Id { get; set; }
}
