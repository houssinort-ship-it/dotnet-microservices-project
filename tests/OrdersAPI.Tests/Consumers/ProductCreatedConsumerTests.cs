using Contracts.Events;
using Microsoft.EntityFrameworkCore;
using OrdersAPI.Consumers;
using OrdersAPI.Tests.Infrastructure;

namespace OrdersAPI.Tests.Consumers;

public class ProductCreatedConsumerTests
{
    [Fact]
    public async Task Consume_WithNewProduct_StoresReadModel()
    {
        await using var context = TestOrdersContext.Create();
        var consumer = TestOrdersContext.CreateConsumer(context);

        var message = new ProductCreated
        {
            ProductId = 42,
            Name = "Mechanical Keyboard",
            StockQuantity = 7,
            Price = 129.99m
        };

        await consumer.Consume(TestOrdersContext.ConsumeContextFor(message));

        var stored = await context.Products.SingleAsync();
        Assert.Equal(42, stored.ProductId);
        Assert.Equal("Mechanical Keyboard", stored.Name);
        Assert.Equal(7, stored.StockQuantity);
        Assert.Equal(129.99m, stored.Price);
    }

    [Fact]
    public async Task Consume_WithDuplicateEvent_IsIdempotentAndUpdatesValues()
    {
        await using var context = TestOrdersContext.Create();
        var consumer = TestOrdersContext.CreateConsumer(context);

        await consumer.Consume(TestOrdersContext.ConsumeContextFor(new ProductCreated
        {
            ProductId = 7,
            Name = "Laptop",
            StockQuantity = 10,
            Price = 1500m
        }));

        await consumer.Consume(TestOrdersContext.ConsumeContextFor(new ProductCreated
        {
            ProductId = 7,
            Name = "Laptop Pro",
            StockQuantity = 5,
            Price = 1650m
        }));

        var products = await context.Products.ToListAsync();
        var stored = Assert.Single(products);
        Assert.Equal("Laptop Pro", stored.Name);
        Assert.Equal(5, stored.StockQuantity);
        Assert.Equal(1650m, stored.Price);
    }

    [Fact]
    public async Task Consume_WithSeveralDistinctProducts_StoresOneRowEach()
    {
        await using var context = TestOrdersContext.Create();
        var consumer = TestOrdersContext.CreateConsumer(context);

        foreach (var id in new[] { 1, 2, 3 })
        {
            await consumer.Consume(TestOrdersContext.ConsumeContextFor(new ProductCreated
            {
                ProductId = id,
                Name = $"Product {id}",
                StockQuantity = id,
                Price = id * 10m
            }));
        }

        Assert.Equal(3, await context.Products.CountAsync());
    }
}
