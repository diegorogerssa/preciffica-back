using Domain.Results;
using MediatR;

namespace Domain.Contracts.Clients;

public class ClientDto
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }
    public string Location { get; set; }
    public int RegistrationYear { get; set; }
}

