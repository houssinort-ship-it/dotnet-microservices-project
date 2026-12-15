using Contracts.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OrdersAPI.Data;
using OrdersAPI.Models;

namespace OrdersAPI.Consumers;

/// <summary>
/// Keeps the local product read model in sync with the Products service.
/// The handler is idempotent: replaying the same event updates the existing row instead of
/// inserting a duplicate.
/// </summary>
public sealed class ProductCreatedConsumer : IConsumer<ProductCreated>
{
    private readonly OrdersAPIContext _context;
    private readonly ILogger<ProductCreatedConsumer> _logger;

    public ProductCreatedConsumer(OrdersAPIContext context, ILogger<ProductCreatedConsumer> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<ProductCreated> context)
    {
        var message = context.Message;
        var cancellationToken = context.CancellationToken;

        var product = await _context.Products
            .FirstOrDefaultAsync(p => p.ProductId == message.ProductId, cancellationToken);

        if (product is null)
        {
            product = new Product { ProductId = message.ProductId };
            _context.Products.Add(product);
            _logger.LogInformation("Storing new product {ProductId} ({Name}) from ProductCreated event",
                message.ProductId, message.Name);
        }
        else
        {
            _logger.LogInformation("Product {ProductId} already known, updating read model", message.ProductId);
        }

        product.Name = message.Name;
        product.StockQuantity = message.StockQuantity;
        product.Price = message.Price;

        await _context.SaveChangesAsync(cancellationToken);
    }
}
