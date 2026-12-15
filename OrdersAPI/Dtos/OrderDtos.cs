using System.ComponentModel.DataAnnotations;
using OrdersAPI.Models;

namespace OrdersAPI.Dtos;

/// <summary>Payload accepted when creating an order.</summary>
public sealed class CreateOrderDto
{
    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(200, MinimumLength = 2)]
    public string CustomerName { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "A valid product identifier is required.")]
    public int ProductId { get; set; }
}

/// <summary>Payload accepted when updating an order.</summary>
public sealed class UpdateOrderDto
{
    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(200, MinimumLength = 2)]
    public string CustomerName { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "A valid product identifier is required.")]
    public int ProductId { get; set; }
}

/// <summary>Order representation returned to API consumers.</summary>
public sealed record OrderDto(int OrderId, DateTime OrderDate, string CustomerName, int ProductId)
{
    public static OrderDto FromEntity(Order order)
        => new(order.OrderId, order.OrderDate, order.CustomerName, order.ProductId);
}

/// <summary>Product read model returned to API consumers.</summary>
public sealed record ProductDto(int ProductId, string Name, int StockQuantity, decimal Price)
{
    public static ProductDto FromEntity(Product product)
        => new(product.ProductId, product.Name, product.StockQuantity, product.Price);
}
