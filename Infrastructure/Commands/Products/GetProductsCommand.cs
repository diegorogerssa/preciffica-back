using Domain.Entities;
using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Products;

public class GetProductsCommand : IRequest<ResultsData<List<Product>>>
{
    
}