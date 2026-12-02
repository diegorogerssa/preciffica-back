using Domain.Entities;
using Domain.Results;
using MediatR;

namespace Domain.Contracts.Recipes;

public class RecipeDto
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Cost { get; set; }
    public decimal Margin { get; set; }
    public decimal SuggestedPrice { get; set; }
}
