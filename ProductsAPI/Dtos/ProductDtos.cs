using System.ComponentModel.DataAnnotations;

namespace ProductsAPI.Dtos;

/// <summary>Payload accepted when creating a product.</summary>
public sealed class CreateProductDto
{
    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
    public int StockQuantity { get; set; }

    [Range(0.01, 1000000, ErrorMessage = "Price must be greater than 0 and at most 1000000.")]
    public decimal Price { get; set; }
}

/// <summary>Payload accepted when updating a product.</summary>
public sealed class UpdateProductDto
{
    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative.")]
    public int StockQuantity { get; set; }

    [Range(0.01, 1000000, ErrorMessage = "Price must be greater than 0 and at most 1000000.")]
    public decimal Price { get; set; }
}

/// <summary>Product representation returned to API consumers.</summary>
public sealed record ProductDto(int ProductId, string Name, int StockQuantity, decimal Price);
