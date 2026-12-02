using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Recipes;

public class UpdateRecipeCommand : IRequest<ResultsData<bool>>
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Cost { get; set; }
}
