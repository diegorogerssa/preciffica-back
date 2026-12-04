using Application.Handlers.Orders;
using Infrastructure.Commands.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Authorize]
[Route("api/orders")]
public class OrdersController : BaseApiController
{
    private readonly GetOrdersHandler _getOrders;
    private readonly GetOrderByIdHandler _getOrderById;
    private readonly CreateOrderHandler _createOrder;
    private readonly UpdateOrderHandler _updateOrder;
    private readonly UpdateOrderStatusHandler _updateOrderStatus;
    private readonly DeleteOrderHandler _deleteOrder;

    public OrdersController(
        GetOrdersHandler getOrders,
        GetOrderByIdHandler getOrderById,
        CreateOrderHandler createOrder,
        UpdateOrderHandler updateOrder,
        UpdateOrderStatusHandler updateOrderStatus,
        DeleteOrderHandler deleteOrder)
    {
        _getOrders = getOrders;
        _getOrderById = getOrderById;
        _createOrder = createOrder;
        _updateOrder = updateOrder;
        _updateOrderStatus = updateOrderStatus;
        _deleteOrder = deleteOrder;
    }

    [HttpGet(Name = "GetOrders")]
    public async Task<IActionResult> GetAllOrders(
        [FromQuery] string? status,
        [FromQuery] int? clientId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        CancellationToken cancellationToken)
    {
        var result = await _getOrders.Handle(new GetOrdersCommand
        {
            Status = status,
            ClientId = clientId,
            StartDate = startDate,
            EndDate = endDate
        }, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrderById(int id, CancellationToken cancellationToken)
    {
        var result = await _getOrderById.Handle(id, cancellationToken);
        return FromResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderCommand command, CancellationToken cancellationToken)
    {
        var result = await _createOrder.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateOrder(int id, [FromBody] UpdateOrderCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var result = await _updateOrder.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var result = await _updateOrderStatus.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id, CancellationToken cancellationToken)
    {
        var result = await _deleteOrder.Handle(new DeleteOrderCommand { Id = id }, cancellationToken);
        return FromResult(result);
    }
}
