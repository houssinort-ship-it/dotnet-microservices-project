using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdersAPI.Data;
using OrdersAPI.Dtos;

namespace OrdersAPI.Controllers;

/// <summary>
/// Exposes the locally replicated product read model.
/// It is populated asynchronously from <c>ProductCreated</c> events, never by querying the
/// Products service database directly.
/// </summary>
[ApiController]
[Route("api/products")]
[Produces("application/json")]
public sealed class ProductsController : ControllerBase
{
    private readonly OrdersAPIContext _context;

    public ProductsController(OrdersAPIContext context)
    {
        _context = context;
    }

    /// <summary>Returns the products known by the Orders service.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ProductDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll(CancellationToken cancellationToken)
    {
        var products = await _context.Products
            .AsNoTracking()
            .OrderBy(p => p.ProductId)
            .Select(p => new ProductDto(p.ProductId, p.Name, p.StockQuantity, p.Price))
            .ToListAsync(cancellationToken);

        return Ok(products);
    }
}
