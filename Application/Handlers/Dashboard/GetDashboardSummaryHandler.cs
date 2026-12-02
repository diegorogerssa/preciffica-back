using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Dashboard;
using MediatR;

namespace Application.Handlers.Dashboard;

public class GetDashboardSummaryHandler : IRequestHandler<GetDashboardSummaryCommand, ResultsData<DashboardMetrics>>
{
    private readonly IOrderRepository _repository;

    public GetDashboardSummaryHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<DashboardMetrics>> Handle(GetDashboardSummaryCommand request, CancellationToken cancellationToken)
    {
        var metrics = await _repository.GetDashboardMetrics(cancellationToken);
        return new ResultsData<DashboardMetrics>(metrics);
    }
}
