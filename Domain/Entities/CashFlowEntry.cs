namespace Domain.Entities;

public class CashFlowEntry
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = "Entrada"; // Entrada | Saida
    public decimal Amount { get; set; }
    public string? Category { get; set; }
    public int? OrderId { get; set; }
    public string Source { get; set; } = "Manual"; // Manual | Pedido | Importacao
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Account Owner { get; set; } = null!;
    public Order? Order { get; set; }
}
