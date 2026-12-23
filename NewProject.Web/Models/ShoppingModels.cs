
using System.ComponentModel.DataAnnotations;

namespace NewProject.UI.Models;

// CATEGORY
public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

// BRAND
public class BrandDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? LogoUrl { get; set; }
}

// CART ITEM
public class CartItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? ImageUrl { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal Subtotal { get; set; }
}

// CART
public class CartDto
{
    public List<CartItemDto> Items { get; set; } = [];
    public decimal Total { get; set; }
}

// ADD CART ITEM
public class AddCartItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; } = 1;
}

// UPDATE CART ITEM
public class UpdateCartItemRequest
{
    public int Quantity { get; set; }
}

// CHECKOUT
public class CheckoutInput
{
    [Required]
    [StringLength(500)]
    public string ShippingAddress { get; set; } = "";
}

// ORDER
public class OrderDto
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "";
    public string PaymentMethod { get; set; } = "";
    public string ShippingAddress { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public List<OrderItemDto> Items { get; set; } = [];
}

// ORDER ITEM
public class OrderItemDto
{
    public int Id { get; set; }
    public int? ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal Subtotal { get; set; }
}

// CUSTOMER PROFILE
public class CustomerProfileDto
{
    public int Id { get; set; }
    public string? CustomerCode { get; set; }

    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";

    public string? PhoneNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }

    public string? Gender { get; set; }
    public string? ProfileImage { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

// UPDATE CUSTOMER PROFILE
public class UpdateProfileInput
{
    [Required]
    [StringLength(100)]
    public string FullName { get; set; } = "";

    [Required]
    [RegularExpression("^(Male|Female)$")]
    public string Gender { get; set; } = "";

    [Phone]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }
}


