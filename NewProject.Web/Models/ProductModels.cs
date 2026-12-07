
namespace NewProject.UI.Models;

public class ProductDto
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public string SKU { get; set; } = "";

    public string Slug { get; set; } = "";

    public decimal Price { get; set; }

    public decimal? CompareAtPrice { get; set; }

    // Present in admin responses.
    // Null in public responses.
    public decimal? CostPrice { get; set; }

    public decimal DiscountPercentage { get; set; }

    public decimal? Weight { get; set; }

    public int? WarrantyMonths { get; set; }

    public int StockQuantity { get; set; }

    public int MinimumStockLevel { get; set; }

    public bool IsNewArrival { get; set; }

    public long ViewCount { get; set; }

    public long SoldCount { get; set; }

    public string? ImageUrl { get; set; }

    public int CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public int BrandId { get; set; }

    public string? BrandName { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}
public class ProductInsertRequestDto
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string SKU { get; set; } = "";
    public string? Slug { get; set; }
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public decimal CostPrice { get; set; }
    public decimal? Weight { get; set; }
    public int? WarrantyMonths { get; set; }
    public int StockQuantity { get; set; }
    public int MinimumStockLevel { get; set; } = 5;
    public bool IsNewArrival { get; set; }
    public int CategoryId { get; set; }
    public int BrandId { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ProductFormInput : ProductInsertRequestDto
{
}



public class ProductReviewDto
{
    public int Id { get; set; }

    public int Rating { get; set; }

    public string Comment { get; set; } = "";

    public string? CustomerName { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}

public class SubmitProductReviewDto
{
    public int Rating { get; set; } = 5;

    public string Comment { get; set; } = "";
}
