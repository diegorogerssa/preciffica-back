namespace Infrastructure.Commands.Clients;

public class UpdateClientCommand
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Location { get; set; }
}
