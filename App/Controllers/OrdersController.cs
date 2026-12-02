using Application.Handlers.Orders;
using Infrastructure.Commands.Orders;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    private readonly GetOrdersHandler _getOrders;
    private readonly CreateOrderHandler _createOrder;
    private readonly UpdateOrderHandler _updateOrder;
    private readonly DeleteOrderHandler _deleteOrder;

    public OrdersController(
        GetOrdersHandler getOrders,
        CreateOrderHandler createOrder,
        UpdateOrderHandler updateOrder,
        DeleteOrderHandler deleteOrder)
    {
        _getOrders = getOrders;
        _createOrder = createOrder;
        _updateOrder = updateOrder;
        _deleteOrder = deleteOrder;
    }

    [HttpGet(Name = "GetOrders")]
    public async Task<IActionResult> GetAllOrders(CancellationToken cancellationToken)
    {
        var result = await _getOrders.Handle(new GetOrdersCommand(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderCommand command, CancellationToken cancellationToken)
    {
        var result = await _createOrder.Handle(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateOrder(int id, [FromBody] UpdateOrderCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var result = await _updateOrder.Handle(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOrder(int id, CancellationToken cancellationToken)
    {
        var result = await _deleteOrder.Handle(new DeleteOrderCommand { Id = id }, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }
}
