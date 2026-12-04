using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Dashboard;
namespace Application.Handlers.Dashboard;

public class GetDashboardSummaryHandler
{
    private readonly IOrderRepository _repository;

    public GetDashboardSummaryHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<DashboardMetrics>> Handle(GetDashboardSummaryCommand request, CancellationToken cancellationToken)
    {
        var metrics = await _repository.GetDashboardMetrics(request.Days, cancellationToken);
        return new ResultsData<DashboardMetrics>(metrics);
    }
}
