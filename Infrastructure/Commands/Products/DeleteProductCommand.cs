using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Products;

public class DeleteProductCommand : IRequest<ResultsData<bool>>
{
    public int Id { get; set; }
}
