using Domain.Contracts.Orders;
using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Repository;
using Domain.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repository;

public class OrderRepository : IOrderRepository
{
    private readonly DataContext _context;
    private readonly ICurrentUserService _currentUser;

    public OrderRepository(DataContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<List<OrderDto>> GetAllOrders(
        StatusOrderEnum? status = null,
        int? clientId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var ownerId = _currentUser.AccountId;
        var query = _context.Orders
            .Where(o => o.OwnerId == ownerId)
            .Include(o => o.User)
                .ThenInclude(u => u.Address)
            .Include(o => o.Recipe)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Recipe)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (clientId.HasValue)
            query = query.Where(o => o.UserId == clientId.Value);

        if (startDate.HasValue)
            query = query.Where(o => o.DateOrder >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(o => o.DateOrder <= endDate.Value);

        var orders = await query
            .OrderByDescending(o => o.DateOrder)
            .ThenByDescending(o => o.Id)
            .ToListAsync(cancellationToken);

        return orders.Select(MapToDto).ToList();
    }

    public async Task<OrderDto?> GetOrderById(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var order = await _context.Orders
            .Where(o => o.OwnerId == ownerId)
            .Include(o => o.User)
                .ThenInclude(u => u.Address)
            .Include(o => o.Recipe)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Recipe)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        return order == null ? null : MapToDto(order);
    }

    public async Task<int> CreateOrder(Order order, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        order.OwnerId = ownerId;

        var clientExists = await _context.Users
            .AnyAsync(u => u.Id == order.UserId && u.OwnerId == ownerId, cancellationToken);
        if (!clientExists)
            throw new InvalidOperationException("Cliente não encontrado.");

        await EnsurePlatformExists(order, cancellationToken);
        await CalculateOrderFinancials(order, ownerId, cancellationToken);

        _context.Orders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);
        await SyncOrderCashFlowAsync(order, cancellationToken);
        return order.Id;
    }

    public async Task<bool> UpdateOrder(Order order, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == order.Id && o.OwnerId == ownerId, cancellationToken);

        if (existing == null) return false;

        var clientExists = await _context.Users
            .AnyAsync(u => u.Id == order.UserId && u.OwnerId == ownerId, cancellationToken);
        if (!clientExists) return false;

        existing.UserId = order.UserId;
        existing.DateOrder = order.DateOrder;
        existing.SaleType = order.SaleType;
        existing.DeliveryFee = order.DeliveryFee;
        existing.Status = order.Status;

        if (order.OrderItems.Count > 0)
        {
            _context.OrderItems.RemoveRange(existing.OrderItems);
            existing.OrderItems = order.OrderItems.Select(oi => new OrderItem
            {
                OrderId = existing.Id,
                RecipeId = oi.RecipeId,
                Quantity = oi.Quantity > 0 ? oi.Quantity : 1
            }).ToList();
            existing.RecipeId = existing.OrderItems.First().RecipeId;
        }
        else if (order.RecipeId > 0)
        {
            existing.RecipeId = order.RecipeId;
        }

        await CalculateOrderFinancials(existing, ownerId, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        await SyncOrderCashFlowAsync(existing, cancellationToken);
        return true;
    }

    public async Task<bool> UpdateOrderStatus(int id, StatusOrderEnum status, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var existing = await _context.Orders
            .FirstOrDefaultAsync(o => o.Id == id && o.OwnerId == ownerId, cancellationToken);
        if (existing == null) return false;

        existing.Status = status;
        await _context.SaveChangesAsync(cancellationToken);
        await SyncOrderCashFlowAsync(existing, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteOrder(int id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var order = await _context.Orders
            .FirstOrDefaultAsync(o => o.Id == id && o.OwnerId == ownerId, cancellationToken);
        if (order == null) return false;

        var linkedCashFlow = await _context.CashFlowEntries
            .Where(c => c.OwnerId == ownerId && c.OrderId == id && c.Source == "Pedido")
            .ToListAsync(cancellationToken);
        if (linkedCashFlow.Count > 0)
        {
            _context.CashFlowEntries.RemoveRange(linkedCashFlow);
        }

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task SyncOrderCashFlowAsync(Order order, CancellationToken cancellationToken)
    {
        var ownerId = order.OwnerId;
        var existingEntries = await _context.CashFlowEntries
            .Where(c => c.OwnerId == ownerId && c.OrderId == order.Id && c.Source == "Pedido")
            .ToListAsync(cancellationToken);

        if (order.Status != StatusOrderEnum.Completed)
        {
            if (existingEntries.Count > 0)
            {
                _context.CashFlowEntries.RemoveRange(existingEntries);
                await _context.SaveChangesAsync(cancellationToken);
            }
            return;
        }

        var clientName = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == order.UserId && u.OwnerId == ownerId)
            .Select(u => u.Name)
            .FirstOrDefaultAsync(cancellationToken);

        var amount = Math.Round(GetEffectiveTotalValue(order), 2);
        if (amount <= 0m) return;

        var description = string.IsNullOrWhiteSpace(clientName)
            ? $"Pedido #{order.Id}"
            : $"Pedido #{order.Id} — {clientName.Trim()}";

        if (existingEntries.Count > 0)
        {
            var primary = existingEntries[0];
            primary.Date = order.DateOrder;
            primary.Description = description;
            primary.Type = "Entrada";
            primary.Amount = amount;
            primary.Category = "Vendas / Pedidos";

            if (existingEntries.Count > 1)
                _context.CashFlowEntries.RemoveRange(existingEntries.Skip(1));
        }
        else
        {
            _context.CashFlowEntries.Add(new CashFlowEntry
            {
                OwnerId = ownerId,
                Date = order.DateOrder,
                Description = description,
                Type = "Entrada",
                Amount = amount,
                Category = "Vendas / Pedidos",
                OrderId = order.Id,
                Source = "Pedido",
                CreatedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<DashboardMetrics> GetDashboardMetrics(int? days, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var query = _context.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.Recipe)
            .Where(o => o.OwnerId == ownerId && o.Status != StatusOrderEnum.Cancelled);

        if (days.HasValue && days.Value > 0)
        {
            var cutoff = DateTime.UtcNow.Date.AddDays(-days.Value + 1);
            query = query.Where(o => o.DateOrder >= cutoff);
        }

        var orders = await query.ToListAsync(cancellationToken);

        decimal totalRevenue = 0m;
        decimal netProfit = 0m;

        foreach (var o in orders)
        {
            var rev = GetEffectiveTotalValue(o);
            totalRevenue += rev;
            netProfit += o.NetProfit;
        }

        return new DashboardMetrics
        {
            TotalRevenue = Math.Round(totalRevenue, 2),
            NetProfit = Math.Round(netProfit, 2),
            OrdersCount = orders.Count,
            MarginPercentage = totalRevenue > 0 ? Math.Round((netProfit / totalRevenue) * 100m, 2) : 0m
        };
    }

    public async Task<List<FinancialPerformance>> GetFinancialPerformance(int days, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var safeDays = days > 0 ? days : 7;
        var cutoff = DateTime.UtcNow.Date.AddDays(-safeDays + 1);

        var orders = await _context.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.Recipe)
            .Where(o => o.OwnerId == ownerId && o.Status != StatusOrderEnum.Cancelled && o.DateOrder >= cutoff)
            .ToListAsync(cancellationToken);

        return orders
            .GroupBy(o => o.DateOrder.Date)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var revenue = Math.Round(g.Sum(GetEffectiveTotalValue), 2);
                var profit = Math.Round(g.Sum(o => o.NetProfit), 2);
                var expenses = Math.Round(Math.Max(0m, revenue - profit), 2);
                return new FinancialPerformance
                {
                    Label = g.Key.ToString("dd/MM"),
                    Revenue = revenue,
                    Expenses = expenses,
                    Profit = profit
                };
            })
            .ToList();
    }

    public async Task<List<TopSellingProduct>> GetTopSellingProducts(int? days, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.AccountId;
        var query = _context.Orders
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Recipe)
            .Include(o => o.Recipe)
            .Where(o => o.OwnerId == ownerId && o.Status != StatusOrderEnum.Cancelled);

        if (days.HasValue && days.Value > 0)
        {
            var cutoff = DateTime.UtcNow.Date.AddDays(-days.Value + 1);
            query = query.Where(o => o.DateOrder >= cutoff);
        }

        var orders = await query.ToListAsync(cancellationToken);

        var sales = new Dictionary<string, (int Qty, decimal Revenue)>();

        foreach (var order in orders)
        {
            if (order.OrderItems.Count > 0)
            {
                foreach (var item in order.OrderItems)
                {
                    var name = item.Recipe?.Name ?? $"Receita #{item.RecipeId}";
                    var rev = item.UnitPrice * item.Quantity;
                    if (sales.TryGetValue(name, out var current))
                        sales[name] = (current.Qty + item.Quantity, current.Revenue + rev);
                    else
                        sales[name] = (item.Quantity, rev);
                }
            }
            else if (order.Recipe != null)
            {
                var name = order.Recipe.Name;
                var rev = order.Recipe.FinalPrice > 0 ? order.Recipe.FinalPrice : order.Recipe.SuggestedPrice;
                if (sales.TryGetValue(name, out var current))
                    sales[name] = (current.Qty + 1, current.Revenue + rev);
                else
                    sales[name] = (1, rev);
            }
        }

        return sales
            .Select(kvp => new TopSellingProduct
            {
                Name = kvp.Key,
                Quantity = kvp.Value.Qty,
                Revenue = Math.Round(kvp.Value.Revenue, 2)
            })
            .OrderByDescending(x => x.Quantity)
            .ThenByDescending(x => x.Revenue)
            .Take(5)
            .ToList();
    }

    private async Task EnsurePlatformExists(Order order, CancellationToken cancellationToken)
    {
        var platform = await _context.PlatformFees.FirstOrDefaultAsync(cancellationToken);
        if (platform == null)
        {
            platform = new PlatformFee
            {
                Name = default,
                PercentageRate = 0
            };
            _context.PlatformFees.Add(platform);
            await _context.SaveChangesAsync(cancellationToken);
        }

        order.PlatformId = platform.Id;
    }

    private async Task CalculateOrderFinancials(Order order, int ownerId, CancellationToken cancellationToken)
    {
        var recipeIds = order.OrderItems.Select(i => i.RecipeId).Distinct().ToList();
        if (recipeIds.Count == 0 && order.RecipeId > 0)
        {
            order.OrderItems.Add(new OrderItem { RecipeId = order.RecipeId, Quantity = 1 });
            recipeIds.Add(order.RecipeId);
        }

        var recipes = await _context.Recipes
            .Where(r => r.OwnerId == ownerId && recipeIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        order.OrderItems = order.OrderItems
            .Where(i => recipes.ContainsKey(i.RecipeId))
            .ToList();

        if (order.OrderItems.Count == 0)
            throw new InvalidOperationException("Nenhuma receita válida encontrada para este pedido.");

        decimal subtotal = 0m;
        decimal totalCost = 0m;
        decimal totalPlatformFee = 0m;
        decimal totalCardFee = 0m;

        foreach (var item in order.OrderItems)
        {
            var recipe = recipes[item.RecipeId];

            var safeYield = recipe.Yield > 0 ? recipe.Yield : 1m;
            var unitBaseCost = recipe.Cost / safeYield;

            var unitPrice = recipe.FinalPrice > 0
                ? recipe.FinalPrice
                : (order.SaleType == SaleType.Platform && recipe.SuggestedPlatformPrice > 0
                    ? recipe.SuggestedPlatformPrice
                    : (recipe.SuggestedPrice > 0 ? recipe.SuggestedPrice : unitBaseCost));

            item.UnitPrice = Math.Round(unitPrice, 2);
            item.UnitCost = Math.Round(unitBaseCost, 2);

            var lineSubtotal = item.UnitPrice * item.Quantity;
            subtotal += lineSubtotal;
            totalCost += item.UnitCost * item.Quantity;

            if (order.SaleType == SaleType.Platform)
            {
                if (recipe.PlatformFeePercentage > 0)
                {
                    totalPlatformFee += lineSubtotal * (recipe.PlatformFeePercentage / 100m);
                }
            }
            else if (recipe.CardFeePercentage > 0)
            {
                totalCardFee += lineSubtotal * (recipe.CardFeePercentage / 100m);
            }
        }

        order.RecipeId = order.OrderItems.First().RecipeId;

        var settings = await _context.GlobalSettings
            .FirstOrDefaultAsync(s => s.OwnerId == ownerId, cancellationToken);
        var companyPct = settings?.CompanyProfitPercentage ?? 10m;
        var salaryPct = settings?.SalaryProfitPercentage ?? 90m;
        var totalProfitPct = companyPct + salaryPct;
        var companyRatio = totalProfitPct > 0 ? companyPct / totalProfitPct : 0.5m;

        order.PlatformFeeAmount = Math.Round(totalPlatformFee, 2);
        order.CardFee = Math.Round(totalCardFee, 2);
        order.TotalValue = Math.Round(subtotal + order.DeliveryFee, 2);
        order.NetProfit = Math.Round(subtotal - totalCost - order.PlatformFeeAmount - order.CardFee, 2);
        order.CompanyProfit = Math.Round(Math.Max(0m, order.NetProfit) * companyRatio, 2);
        order.SalaryProfit = Math.Round(Math.Max(0m, order.NetProfit) - order.CompanyProfit, 2);
    }

    private static decimal GetEffectiveTotalValue(Order o)
    {
        if (o.TotalValue > 0) return o.TotalValue;
        if (o.OrderItems.Count > 0)
            return o.OrderItems.Sum(i => i.UnitPrice * i.Quantity) + o.DeliveryFee;
        if (o.Recipe != null)
            return (o.Recipe.FinalPrice > 0 ? o.Recipe.FinalPrice : o.Recipe.SuggestedPrice) + o.DeliveryFee;
        return 0m;
    }

    private static OrderDto MapToDto(Order o)
    {
        var items = o.OrderItems.Count > 0
            ? o.OrderItems.Select(oi => new OrderItemDto
            {
                RecipeId = oi.RecipeId,
                RecipeName = oi.Recipe?.Name ?? $"Receita #{oi.RecipeId}",
                Quantity = oi.Quantity,
                UnitPrice = oi.UnitPrice,
                UnitCost = oi.UnitCost,
                Subtotal = Math.Round(oi.UnitPrice * oi.Quantity, 2)
            }).ToList()
            : (o.Recipe != null
                ? new List<OrderItemDto>
                {
                    new()
                    {
                        RecipeId = o.RecipeId,
                        RecipeName = o.Recipe.Name,
                        Quantity = 1,
                        UnitPrice = o.Recipe.FinalPrice > 0 ? o.Recipe.FinalPrice : o.Recipe.SuggestedPrice,
                        UnitCost = o.Recipe.Cost,
                        Subtotal = o.Recipe.FinalPrice > 0 ? o.Recipe.FinalPrice : o.Recipe.SuggestedPrice
                    }
                }
                : new List<OrderItemDto>());

        var summary = items.Count > 0
            ? string.Join(", ", items.Select(i => $"{i.Quantity}x {i.RecipeName}"))
            : "Sem itens";

        var fallbackLocation = o.User?.Address != null
            ? string.Join(", ", new[] { o.User.Address.District, o.User.Address.City }.Where(s => !string.IsNullOrWhiteSpace(s)))
            : null;

        return new OrderDto
        {
            Id = o.Id,
            ClientId = o.UserId,
            RecipeId = o.RecipeId,
            Date = o.DateOrder,
            ClientName = o.User?.Name ?? $"Cliente #{o.UserId}",
            ClientPhone = !string.IsNullOrWhiteSpace(o.User?.Phone) ? o.User.Phone : o.User?.Address?.Phone,
            ClientLocation = !string.IsNullOrWhiteSpace(o.User?.Location) ? o.User.Location : fallbackLocation,
            ItemsSummary = summary,
            SaleType = o.SaleType.ToString(),
            DeliveryFee = o.DeliveryFee,
            PlatformFeeAmount = o.PlatformFeeAmount,
            CardFee = o.CardFee,
            TotalValue = GetEffectiveTotalValue(o),
            NetProfit = o.NetProfit,
            CompanyProfit = o.CompanyProfit,
            SalaryProfit = o.SalaryProfit,
            Status = o.Status.ToString(),
            Items = items
        };
    }
}
