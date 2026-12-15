using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductsAPI.Data;
using ProductsAPI.Dtos;
using ProductsAPI.Models;
using Contracts.Events;

namespace ProductsAPI.Controllers;

/// <summary>Manages the product catalogue and publishes integration events.</summary>
[ApiController]
[Route("api/products")]
[Produces("application/json")]
public sealed class ProductsController : ControllerBase
{
    private readonly ProductsAPIContext _context;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(
        ProductsAPIContext context,
        IPublishEndpoint publishEndpoint,
        ILogger<ProductsController> logger)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    /// <summary>Returns every product.</summary>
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

    /// <summary>Returns a single product.</summary>
    [HttpGet("{productId:int}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetById(int productId, CancellationToken cancellationToken)
    {
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProductId == productId, cancellationToken);

        if (product is null)
            return NotFound(new ProblemDetails { Title = "Product not found", Detail = $"No product with id {productId}.", Status = StatusCodes.Status404NotFound });

        return Ok(new ProductDto(product.ProductId, product.Name, product.StockQuantity, product.Price));
    }

    /// <summary>Creates a product and publishes a <see cref="ProductCreated"/> event.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductDto dto, CancellationToken cancellationToken)
    {
        var product = new Product
        {
            Name = dto.Name.Trim(),
            StockQuantity = dto.StockQuantity,
            Price = dto.Price
        };

        _context.Products.Add(product);
        await _context.SaveChangesAsync(cancellationToken);

        // The event is published after the local transaction succeeded; downstream services
        // keep their own copy of the data they need (database per service).
        await _publishEndpoint.Publish(new ProductCreated
        {
            ProductId = product.ProductId,
            Name = product.Name,
            StockQuantity = product.StockQuantity,
            Price = product.Price
        }, cancellationToken);

        _logger.LogInformation("Product {ProductId} created and ProductCreated event published", product.ProductId);

        var response = new ProductDto(product.ProductId, product.Name, product.StockQuantity, product.Price);
        return CreatedAtAction(nameof(GetById), new { productId = product.ProductId }, response);
    }

    /// <summary>Updates an existing product.</summary>
    [HttpPut("{productId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int productId, [FromBody] UpdateProductDto dto, CancellationToken cancellationToken)
    {
        var product = await _context.Products.FindAsync([productId], cancellationToken);
        if (product is null)
            return NotFound(new ProblemDetails { Title = "Product not found", Detail = $"No product with id {productId}.", Status = StatusCodes.Status404NotFound });

        product.Name = dto.Name.Trim();
        product.StockQuantity = dto.StockQuantity;
        product.Price = dto.Price;

        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    /// <summary>Deletes a product.</summary>
    [HttpDelete("{productId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int productId, CancellationToken cancellationToken)
    {
        var product = await _context.Products.FindAsync([productId], cancellationToken);
        if (product is null)
            return NotFound(new ProblemDetails { Title = "Product not found", Detail = $"No product with id {productId}.", Status = StatusCodes.Status404NotFound });

        _context.Products.Remove(product);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
