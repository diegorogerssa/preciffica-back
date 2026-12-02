using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Results;
using MediatR;

namespace Domain.Contracts.Orders;

public class OrderDto
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string ClientName { get; set; }
    public string ItemsSummary { get; set; } // e.g. "1 items - Bolo de Chocolate"
    public decimal TotalValue { get; set; }
    public decimal NetProfit { get; set; }
    public string Status { get; set; }
}
