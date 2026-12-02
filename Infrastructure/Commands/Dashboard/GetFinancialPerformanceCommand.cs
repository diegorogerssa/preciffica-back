using Domain.Entities;
using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Dashboard;

public class GetFinancialPerformanceCommand : IRequest<ResultsData<List<FinancialPerformance>>>
{
    
}
