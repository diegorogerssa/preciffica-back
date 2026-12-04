using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Repository;
using Domain.Results;
using Infrastructure.Commands.Orders;

namespace Application.Handlers.Orders;

public class UpdateOrderHandler
{
    private readonly IOrderRepository _repository;

    public UpdateOrderHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<bool>> Handle(UpdateOrderCommand request, CancellationToken cancellationToken)
    {
        if (request.ClientId <= 0)
            return new ResultsData<bool>(false, false, "Selecione um cliente válido.");

        var items = (request.Items != null && request.Items.Count > 0)
            ? request.Items.Where(i => i.RecipeId > 0 && i.Quantity > 0).ToList()
            : (request.RecipeId > 0 ? new List<OrderItemInput> { new() { RecipeId = request.RecipeId, Quantity = 1 } } : new List<OrderItemInput>());

        if (items.Count == 0)
            return new ResultsData<bool>(false, false, "O pedido deve conter pelo menos uma receita.");

        var saleType = string.Equals(request.SaleType, "ifood", StringComparison.OrdinalIgnoreCase)
            || string.Equals(request.SaleType, "platform", StringComparison.OrdinalIgnoreCase)
            ? SaleType.Platform
            : SaleType.Direct;

        var status = Enum.TryParse<StatusOrderEnum>(request.Status, true, out var parsedStatus)
            ? parsedStatus
            : StatusOrderEnum.Pending;

        var order = new Order
        {
            Id = request.Id,
            UserId = request.ClientId,
            RecipeId = items[0].RecipeId,
            DateOrder = request.Date == default ? DateTime.UtcNow : request.Date,
            SaleType = saleType,
            DeliveryFee = request.DeliveryFee,
            Status = status,
            OrderItems = items.Select(i => new OrderItem
            {
                OrderId = request.Id,
                RecipeId = i.RecipeId,
                Quantity = i.Quantity
            }).ToList()
        };

        var success = await _repository.UpdateOrder(order, cancellationToken);

        return success
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Pedido não encontrado.");
    }
}
