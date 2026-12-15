using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OrdersAPI.Models;

/// <summary>
/// Local read model of a product, kept in sync by <see cref="Consumers.ProductCreatedConsumer"/>.
/// The Orders service never queries the Products database directly (database per service).
/// </summary>
public class Product
{
    /// <summary>Same identifier as in the Products service.</summary>
    public int ProductId { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }
}
