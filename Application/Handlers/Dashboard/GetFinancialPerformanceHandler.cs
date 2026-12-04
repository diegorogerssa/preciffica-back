using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Dashboard;
namespace Application.Handlers.Dashboard;

public class GetFinancialPerformanceHandler
{
    private readonly IOrderRepository _repository;

    public GetFinancialPerformanceHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<FinancialPerformance>>> Handle(GetFinancialPerformanceCommand request, CancellationToken cancellationToken)
    {
        var data = await _repository.GetFinancialPerformance(request.Days, cancellationToken);
        return new ResultsData<List<FinancialPerformance>>(data);
    }
}
