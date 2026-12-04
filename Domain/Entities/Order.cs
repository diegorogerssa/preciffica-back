using System.Runtime.InteropServices.JavaScript;
using Domain.Entities.Enums;

namespace Domain.Entities;

public class Order
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public DateTime DateOrder { get; set; }
    public StatusOrderEnum Status { get; set; }
    public int RecipeId { get; set; }
    public int UserId { get; set; }
    public int PlatformId { get; set; }

    public Account Owner { get; set; } = null!;
    
    // Financial Tracking
    public SaleType SaleType { get; set; }                 // Direta ou Plataforma
    public decimal DeliveryFee { get; set; }               // Taxa de Entrega
    public decimal TotalValue { get; set; }                // Total do Pedido (Subtotal + Entrega)
    public decimal CardFee { get; set; }                   // Taxa de Cartão (valor)
    public decimal PlatformFeeAmount { get; set; }         // Taxa de Plataforma (valor) - Renamed to avoid conflict with navigation property
    public decimal NetProfit { get; set; }                 // Lucro Líquido
    public decimal CompanyProfit { get; set; }             // Lucro Empresa
    public decimal SalaryProfit { get; set; }              // Lucro Salário
    
    public Recipe Recipe { get; set; }
    public User User { get; set; }
    public PlatformFee PlatformFee { get; set; }
    public Price? Price { get; set; }
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}