using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductsAPI.Models;

/// <summary>Product owned by the Products service (source of truth for the catalogue).</summary>
public class Product
{
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
    public int StockQuantity { get; set; }

    [Range(0.01, 1000000, ErrorMessage = "Price must be greater than 0 and at most 1000000.")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }
}
