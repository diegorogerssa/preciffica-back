using Domain.Results;
namespace Infrastructure.Commands.Recipes;

public class UpdateRecipeCommand
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Cost { get; set; }
}
