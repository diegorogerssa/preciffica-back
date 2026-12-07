using Application.Handlers;
using Application.Handlers.Products;
using Domain.Contracts.Common;
using Infrastructure.Commands.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[Authorize]
[Route("api/products")]
public class ProductsController : BaseApiController
{
    private readonly GetAllProductsHandler _getAllProducts;
    private readonly GetProductByIdHandler _getProductById;
    private readonly CreateProductHandler _createProduct;
    private readonly UpdateProductHandler _updateProduct;
    private readonly DeleteProductHandler _deleteProduct;
    private readonly BulkDeleteProductsHandler _bulkDeleteProducts;
    private readonly GetProductPriceHistoryHandler _getPriceHistory;
    private readonly AddProductPurchaseHandler _addPurchase;

    public ProductsController(
        GetAllProductsHandler getAllProducts,
        GetProductByIdHandler getProductById,
        CreateProductHandler createProduct,
        UpdateProductHandler updateProduct,
        DeleteProductHandler deleteProduct,
        BulkDeleteProductsHandler bulkDeleteProducts,
        GetProductPriceHistoryHandler getPriceHistory,
        AddProductPurchaseHandler addPurchase)
    {
        _getAllProducts = getAllProducts;
        _getProductById = getProductById;
        _createProduct = createProduct;
        _updateProduct = updateProduct;
        _deleteProduct = deleteProduct;
        _bulkDeleteProducts = bulkDeleteProducts;
        _getPriceHistory = getPriceHistory;
        _addPurchase = addPurchase;
    }

    [HttpGet(Name = "GetProducts")]
    public async Task<IActionResult> GetAllProducts(CancellationToken cancellationToken)
    {
        var result = await _getAllProducts.Handle(new GetProductsCommand(), cancellationToken);
        return FromResult(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetProductById(int id, CancellationToken cancellationToken)
    {
        var result = await _getProductById.Handle(id, cancellationToken);
        return FromResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductCommand command, CancellationToken cancellationToken)
    {
        var result = await _createProduct.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] UpdateProductCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var result = await _updateProduct.Handle(command, cancellationToken);
        return FromResult(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        var result = await _deleteProduct.Handle(new DeleteProductCommand { Id = id }, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("bulk-delete")]
    public async Task<IActionResult> BulkDeleteProducts([FromBody] BulkDeleteRequest request, CancellationToken cancellationToken)
    {
        var result = await _bulkDeleteProducts.Handle(request, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("{id}/price-history")]
    public async Task<IActionResult> GetPriceHistory(int id, CancellationToken cancellationToken)
    {
        var result = await _getPriceHistory.Handle(new GetPriceHistoryQuery { ProductId = id }, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("{id}/purchases")]
    public async Task<IActionResult> AddPurchase(int id, [FromBody] AddPriceHistoryCommand command, CancellationToken cancellationToken)
    {
        command.ProductId = id;
        var result = await _addPurchase.Handle(command, cancellationToken);
        return FromResult(result);
    }
}
