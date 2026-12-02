using Domain.Results;
namespace Infrastructure.Commands.Clients;

public class CreateClientCommand
{
    public string Name { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }
    public string Location { get; set; }
}
