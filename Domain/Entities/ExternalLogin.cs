namespace Domain.Entities;

public class ExternalLogin
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public string Provider { get; set; } = string.Empty; // e.g. "Google", "Facebook"
    public string ProviderKey { get; set; } = string.Empty;
    public string? ProviderEmail { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Account Account { get; set; } = null!;
}
