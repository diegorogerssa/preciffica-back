using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Recipes;

public class DeleteRecipeCommand : IRequest<ResultsData<bool>>
{
    public int Id { get; set; }
}
