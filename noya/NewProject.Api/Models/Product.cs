
using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models;

public class Product
{
    public int Id { get; set; }

    [Required]
    [MaxLength(160)]
    public string Name { get; set; } = "";

    [MaxLength(2000)]
    public string Description { get; set; } = "";

    [Required]
    [MaxLength(50)]
    public string SKU { get; set; } = "";

    [Required]
    [MaxLength(200)]
    public string Slug { get; set; } = "";

    public decimal Price { get; set; }

    public decimal? CompareAtPrice { get; set; }

    public decimal CostPrice { get; set; }

    // Automatically calculated from Price and CompareAtPrice.
    // This is not independently editable.
    public decimal DiscountPercentage
    {
        get
        {
            if (!CompareAtPrice.HasValue ||
                CompareAtPrice.Value <= 0 ||
                CompareAtPrice.Value <= Price)
            {
                return 0;
            }

            return Math.Round(
                ((CompareAtPrice.Value - Price) /
                 CompareAtPrice.Value) * 100,
                2,
                MidpointRounding.AwayFromZero);
        }
    }

    public decimal? Weight { get; set; }

    public int? WarrantyMonths { get; set; }
    
    public int StockQuantity { get; set; }

    public int MinimumStockLevel { get; set; } = 5;

    public bool IsNewArrival { get; set; }

    public long ViewCount { get; set; }

    public long SoldCount { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public int BrandId { get; set; }

    public Brand Brand { get; set; } = null!;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }
        = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}
