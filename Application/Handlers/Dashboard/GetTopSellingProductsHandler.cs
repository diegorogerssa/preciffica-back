using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Dashboard;
using MediatR;

namespace Application.Handlers.Dashboard;

public class GetTopSellingProductsHandler : IRequestHandler<GetTopSellingProductsCommand, ResultsData<List<TopSellingProduct>>>
{
    private readonly IOrderRepository _repository;

    public GetTopSellingProductsHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<TopSellingProduct>>> Handle(GetTopSellingProductsCommand request, CancellationToken cancellationToken)
    {
        var data = await _repository.GetTopSellingProducts(cancellationToken);
        return new ResultsData<List<TopSellingProduct>>(data);
    }
}
