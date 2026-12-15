using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrdersAPI.Data;
using OrdersAPI.Dtos;
using OrdersAPI.Models;

namespace OrdersAPI.Controllers;

/// <summary>Manages customer orders.</summary>
[ApiController]
[Route("api/orders")]
[Produces("application/json")]
public sealed class OrdersController : ControllerBase
{
    private readonly OrdersAPIContext _context;

    public OrdersController(OrdersAPIContext context)
    {
        _context = context;
    }

    /// <summary>Returns every order.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<OrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<OrderDto>>> GetAll(CancellationToken cancellationToken)
    {
        var orders = await _context.Orders
            .AsNoTracking()
            .OrderBy(o => o.OrderId)
            .Select(o => new OrderDto(o.OrderId, o.OrderDate, o.CustomerName, o.ProductId))
            .ToListAsync(cancellationToken);

        return Ok(orders);
    }

    /// <summary>Returns a single order.</summary>
    [HttpGet("{orderId:int}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> GetById(int orderId, CancellationToken cancellationToken)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrderId == orderId, cancellationToken);

        if (order is null)
            return NotFound(new ProblemDetails { Title = "Order not found", Detail = $"No order with id {orderId}.", Status = StatusCodes.Status404NotFound });

        return Ok(OrderDto.FromEntity(order));
    }

    /// <summary>Creates an order.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderDto>> Create([FromBody] CreateOrderDto dto, CancellationToken cancellationToken)
    {
        var order = new Order
        {
            CustomerName = dto.CustomerName.Trim(),
            ProductId = dto.ProductId,
            OrderDate = DateTime.UtcNow
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync(cancellationToken);

        var response = OrderDto.FromEntity(order);
        return CreatedAtAction(nameof(GetById), new { orderId = order.OrderId }, response);
    }

    /// <summary>Updates an existing order.</summary>
    [HttpPut("{orderId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int orderId, [FromBody] UpdateOrderDto dto, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync([orderId], cancellationToken);
        if (order is null)
            return NotFound(new ProblemDetails { Title = "Order not found", Detail = $"No order with id {orderId}.", Status = StatusCodes.Status404NotFound });

        order.CustomerName = dto.CustomerName.Trim();
        order.ProductId = dto.ProductId;

        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    /// <summary>Deletes an order.</summary>
    [HttpDelete("{orderId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int orderId, CancellationToken cancellationToken)
    {
        var order = await _context.Orders.FindAsync([orderId], cancellationToken);
        if (order is null)
            return NotFound(new ProblemDetails { Title = "Order not found", Detail = $"No order with id {orderId}.", Status = StatusCodes.Status404NotFound });

        _context.Orders.Remove(order);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
