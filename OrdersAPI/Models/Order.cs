using System.ComponentModel.DataAnnotations;

namespace OrdersAPI.Models;

/// <summary>Customer order handled by the Orders service.</summary>
public class Order
{
    public int OrderId { get; set; }

    /// <summary>Creation timestamp, always stored in UTC.</summary>
    public DateTime OrderDate { get; set; }

    [Required(ErrorMessage = "Customer name is required.")]
    [StringLength(200, MinimumLength = 2)]
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Identifier of the product in the Products service.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "A valid product identifier is required.")]
    public int ProductId { get; set; }
}
