using Domain.Contracts.Orders;
using Domain.Entities;
using Domain.Entities.Enums;
using Domain.Results;
using Domain.Repository;
using Infrastructure.Commands.Orders;
using MediatR;

namespace Application.Handlers.Orders;

public class CreateOrderHandler : IRequestHandler<CreateOrderCommand, ResultsData<int>>
{
    private readonly IOrderRepository _repository;

    public CreateOrderHandler(IOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task<ResultsData<int>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        // Basic implementation - in real world would calculate price based on recipe cost + margin
        var order = new Order
        {
            UserId = request.ClientId,
            RecipeId = request.RecipeId,
            DateOrder = request.Date,
            Status = StatusOrderEnum.Pending, // Assuming Pending is a valid status
            PlatformId = 1, // Default platform
            // Price would be calculated here
            Price = new Price
            {
                CompanyProfit = 10, // Mocked
                ProfitSalary = 5,
                TaxExpenses = 2,
                ValueCardFee = 1,
                ValuePlatformFeeId = 1
            }
        };

        var orderId = await _repository.CreateOrder(order, cancellationToken);
        return new ResultsData<int>(orderId);
    }
}
