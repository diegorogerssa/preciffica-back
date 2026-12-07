using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Orders;

namespace Application.Handlers.Orders;

public class CreateOrderHandler
{
    private readonly IOrderRepository _repository;

    public CreateOrderHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<int>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        if (request.ClientId <= 0)
            return new ResultsData<int>(0, false, "Selecione um cliente válido.");

        var items = (request.Items != null && request.Items.Count > 0)
            ? request.Items.Where(i => i.RecipeId > 0 && i.Quantity > 0).ToList()
            : (request.RecipeId > 0 ? new List<OrderItemInput> { new() { RecipeId = request.RecipeId, Quantity = 1 } } : new List<OrderItemInput>());

        if (items.Count == 0)
            return new ResultsData<int>(0, false, "Adicione pelo menos uma receita ao pedido.");

        if (items.Any(i => i.Quantity > 1_000_000))
            return new ResultsData<int>(0, false, "A quantidade por item do pedido não pode ultrapassar 1.000.000.");

        if (request.DeliveryFee < 0)
            return new ResultsData<int>(0, false, "A taxa de entrega não pode ser negativa.");
        if (request.DeliveryFee > 1_000_000m)
            return new ResultsData<int>(0, false, "A taxa de entrega não pode ultrapassar R$ 1.000.000,00.");

        var saleType = string.Equals(request.SaleType, "ifood", StringComparison.OrdinalIgnoreCase)
            || string.Equals(request.SaleType, "platform", StringComparison.OrdinalIgnoreCase)
            ? SaleType.Platform
            : SaleType.Direct;

        var status = Enum.TryParse<StatusOrderEnum>(request.Status, true, out var parsedStatus)
            ? parsedStatus
            : StatusOrderEnum.Pending;

        var order = new Order
        {
            UserId = request.ClientId,
            RecipeId = items[0].RecipeId,
            DateOrder = request.Date == default ? DateTime.UtcNow : request.Date,
            Status = status,
            SaleType = saleType,
            DeliveryFee = request.DeliveryFee,
            OrderItems = items.Select(i => new OrderItem
            {
                RecipeId = i.RecipeId,
                Quantity = i.Quantity
            }).ToList()
        };

        var orderId = await _repository.CreateOrder(order, cancellationToken);
        return new ResultsData<int>(orderId, true);
    }
}
