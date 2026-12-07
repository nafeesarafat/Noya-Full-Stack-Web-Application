

namespace NewProject.UI.Models.Admin;

public class OrderStatistics
{
    public int Total { get; set; }
    public int Pending { get; set; }
    public int Confirmed { get; set; }
    public int Processing { get; set; }
    public int Shipped { get; set; }
    public int Delivered { get; set; }
    public int Cancelled { get; set; }
    public int Returned { get; set; }
    public decimal Revenue { get; set; }
}

public class OrderListResponse
{
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public List<AdminOrderRow> Orders { get; set; } = [];
}

public class AdminOrderRow
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public int UserId { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public string? CustomerPhone { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "";
    public string PaymentMethod { get; set; } = "";
    public string ShippingAddress { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public int ItemCount { get; set; }
}

public class ShippingMethodDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal BaseCharge { get; set; }
    public int EstimatedDeliveryDays { get; set; }
}

public class RefundDto
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public string? CustomerName { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "";
    public string? AdminNote { get; set; }
    public DateTime RequestedAtUtc { get; set; }
}

public class InventoryOverview
{
    public int TotalProducts { get; set; }
    public int InStock { get; set; }
    public int LowStock { get; set; }
    public int OutOfStock { get; set; }
    public decimal StockValue { get; set; }
    public decimal RetailValue { get; set; }
}

public class InventoryProduct
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string SKU { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string Category { get; set; } = "";
    public string Brand { get; set; } = "";
    public int StockQuantity { get; set; }
    public int MinimumStockLevel { get; set; }
    public decimal CostPrice { get; set; }
    public decimal Price { get; set; }
    public decimal StockValue { get; set; }
    public string StockStatus { get; set; } = "";
}

public class InventoryProductResponse
{
    public int Total { get; set; }
    public int Page { get; set; }
    public List<InventoryProduct> Products { get; set; } = [];
}

public class StockHistoryResponse
{
    public int Total { get; set; }
    public int Page { get; set; }
    public List<StockHistoryRow> History { get; set; } = [];
}

public class StockHistoryRow
{
    public long Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string SKU { get; set; } = "";
    public int PreviousQuantity { get; set; }
    public int ChangeQuantity { get; set; }
    public int NewQuantity { get; set; }
    public string MovementType { get; set; } = "";
    public string Reason { get; set; } = "";
    public int? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class CustomerStatistics
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Blocked { get; set; }
    public int Verified { get; set; }
    public int NewThisMonth { get; set; }
}

public class CustomerListResponse
{
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public List<AdminCustomerRow> Customers { get; set; } = [];
}

public class AdminCustomerRow
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? CustomerCode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ProfileImage { get; set; }
    public bool IsActive { get; set; }
    public bool IsEmailVerified { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
    public int TotalOrders { get; set; }
    public int TotalReviews { get; set; }
}

public class CustomerGroupDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public int MemberCount { get; set; }
}

public class CustomerReviewDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string? CustomerName { get; set; }
    public int ProductId { get; set; }
    public string? ProductName { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}

public class CustomerDetailResponse
{
    public CustomerDetail Customer { get; set; } = new();
    public int TotalOrders { get; set; }
    public decimal TotalSpent { get; set; }
    public int TotalReviews { get; set; }
    public List<CustomerOrderRow> Orders { get; set; } = [];
    public List<CustomerReviewDto> Reviews { get; set; } = [];
    public List<CustomerGroupDto> Groups { get; set; } = [];
}

public class CustomerDetail
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? CustomerCode { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? ProfileImage { get; set; }
    public bool IsActive { get; set; }
    public bool IsEmailVerified { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
}

public class CustomerOrderRow
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}
