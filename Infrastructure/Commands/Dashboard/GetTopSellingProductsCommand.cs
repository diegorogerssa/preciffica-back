using Domain.Entities;
using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Dashboard;

public class GetTopSellingProductsCommand : IRequest<ResultsData<List<TopSellingProduct>>>
{
    
}
