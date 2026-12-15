using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using OrdersAPI.Consumers;
using OrdersAPI.Data;

namespace OrdersAPI.Tests.Infrastructure;

internal static class TestOrdersContext
{
    public static OrdersAPIContext Create()
    {
        var options = new DbContextOptionsBuilder<OrdersAPIContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new OrdersAPIContext(options);
    }

    public static ConsumeContext<T> ConsumeContextFor<T>(T message, CancellationToken cancellationToken = default)
        where T : class
    {
        var context = Substitute.For<ConsumeContext<T>>();
        context.Message.Returns(message);
        context.CancellationToken.Returns(cancellationToken);
        return context;
    }

    public static ProductCreatedConsumer CreateConsumer(OrdersAPIContext context)
        => new(context, NullLogger<ProductCreatedConsumer>.Instance);
}
