using Domain.Entities;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Dashboard;
using MediatR;

namespace Application.Handlers.Dashboard;

public class GetFinancialPerformanceHandler : IRequestHandler<GetFinancialPerformanceCommand, ResultsData<List<FinancialPerformance>>>
{
    private readonly IOrderRepository _repository;

    public GetFinancialPerformanceHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<List<FinancialPerformance>>> Handle(GetFinancialPerformanceCommand request, CancellationToken cancellationToken)
    {
        var data = await _repository.GetFinancialPerformance(cancellationToken);
        return new ResultsData<List<FinancialPerformance>>(data);
    }
}
