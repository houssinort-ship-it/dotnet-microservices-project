using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdersAPI.Controllers;
using OrdersAPI.Dtos;
using OrdersAPI.Tests.Infrastructure;

namespace OrdersAPI.Tests.Controllers;

public class OrdersControllerTests
{
    [Fact]
    public async Task Create_WithValidPayload_ReturnsCreatedAtAction()
    {
        await using var context = TestOrdersContext.Create();
        var controller = new OrdersController(context);

        var result = await controller.Create(new CreateOrderDto { CustomerName = " Ada ", ProductId = 3 }, default);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var dto = Assert.IsType<OrderDto>(created.Value);
        Assert.Equal("Ada", dto.CustomerName);
        Assert.Equal(3, dto.ProductId);
        Assert.NotEqual(default, dto.OrderDate);
        Assert.Equal("GetById", created.ActionName);
        Assert.Single(await context.Orders.ToListAsync());
    }

    [Fact]
    public async Task GetById_WhenOrderIsMissing_ReturnsNotFound()
    {
        await using var context = TestOrdersContext.Create();
        var controller = new OrdersController(context);

        var result = await controller.GetById(404, default);

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task Update_WhenOrderExists_ChangesCustomerName()
    {
        await using var context = TestOrdersContext.Create();
        var controller = new OrdersController(context);
        var created = await controller.Create(new CreateOrderDto { CustomerName = "Ada", ProductId = 1 }, default);
        var orderId = Assert.IsType<OrderDto>(Assert.IsType<CreatedAtActionResult>(created.Result).Value).OrderId;

        var result = await controller.Update(orderId, new UpdateOrderDto { CustomerName = "Grace", ProductId = 2 }, default);

        Assert.IsType<NoContentResult>(result);
        var stored = await context.Orders.SingleAsync();
        Assert.Equal("Grace", stored.CustomerName);
        Assert.Equal(2, stored.ProductId);
    }

    [Fact]
    public async Task Delete_WhenOrderExists_RemovesRow()
    {
        await using var context = TestOrdersContext.Create();
        var controller = new OrdersController(context);
        var created = await controller.Create(new CreateOrderDto { CustomerName = "Alan", ProductId = 1 }, default);
        var orderId = Assert.IsType<OrderDto>(Assert.IsType<CreatedAtActionResult>(created.Result).Value).OrderId;

        var result = await controller.Delete(orderId, default);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(await context.Orders.ToListAsync());
    }
}
