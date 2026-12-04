namespace Domain.Entities;

public class User
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Location { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsAdmin { get; set; }
    public string? Nickname { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string Password { get; set; } = string.Empty;
    public string? ProfileImage { get; set; }
    public Account Owner { get; set; } = null!;
    public Address? Address { get; set; }
}