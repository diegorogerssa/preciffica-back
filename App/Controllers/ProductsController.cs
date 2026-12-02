using Application.Handlers;
using Application.Handlers.Products;
using Infrastructure.Commands.Products;
using Microsoft.AspNetCore.Mvc;

namespace App.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly GetAllProductsHandler _getAllProducts;
    private readonly CreateProductHandler _createProduct;
    private readonly UpdateProductHandler _updateProduct;
    private readonly DeleteProductHandler _deleteProduct;

    public ProductsController(
        GetAllProductsHandler getAllProducts,
        CreateProductHandler createProduct,
        UpdateProductHandler updateProduct,
        DeleteProductHandler deleteProduct)
    {
        _getAllProducts = getAllProducts;
        _createProduct = createProduct;
        _updateProduct = updateProduct;
        _deleteProduct = deleteProduct;
    }

    [HttpGet(Name = "GetProducts")]
    public async Task<IActionResult> GetAllProducts(CancellationToken cancellationToken)
    {
        var result = await _getAllProducts.Handle(new GetProductsCommand(), cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductCommand command, CancellationToken cancellationToken)
    {
        var result = await _createProduct.Handle(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] UpdateProductCommand command, CancellationToken cancellationToken)
    {
        command.Id = id;
        var result = await _updateProduct.Handle(command, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        var result = await _deleteProduct.Handle(new DeleteProductCommand { Id = id }, cancellationToken);
        return result.IsSuccess ? Ok(result) : BadRequest(result.Message);
    }
}