namespace Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; }
    public bool IsAdmin { get; set; }
    public string? Nickname { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string Password { get; set; }
    public string? ProfileImage { get; set; }
    public Address? Address { get; set; }
}