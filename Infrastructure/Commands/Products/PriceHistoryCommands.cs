using Domain.Results;
using MediatR;

namespace Infrastructure.Commands.Products;

public class AddPriceHistoryCommand : IRequest<ResultsData<int>>
{
    public int ProductId { get; set; }
    public decimal Price { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string Supplier { get; set; }
}

public class GetPriceHistoryQuery : IRequest<ResultsData<List<PriceHistoryDto>>>
{
    public int ProductId { get; set; }
}

public class PriceHistoryDto
{
    public int Id { get; set; }
    public decimal Price { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string Supplier { get; set; }
}
