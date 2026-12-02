using Domain.Entities;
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
        var order = new Order
        {
            Id = request.Id,
            UserId = request.ClientId,
            RecipeId = request.RecipeId,
            DateOrder = request.Date
        };

        var success = await _repository.UpdateOrder(order, cancellationToken);
        
        return success 
            ? new ResultsData<bool>(true, true)
            : new ResultsData<bool>(false, false, "Order not found");
    }
}
