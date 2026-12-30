using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.DTOs;
using NewProject.Api.Models;
using NewProject.Api.Models.AdminManagement;
using NewProject.Api.Services;
using System.Security.Claims;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize(Roles = "Customer")]
public class CartController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly OrderInvoiceEmailService _invoiceEmailService;
    private readonly ILogger<CartController> _logger;

    private readonly NotificationService _notificationService;

    public CartController(
    AppDbContext db,
    OrderInvoiceEmailService invoiceEmailService,
    ILogger<CartController> logger,
    NotificationService notificationService)
    {
        _db = db;
        _invoiceEmailService = invoiceEmailService;
        _logger = logger;
        _notificationService = notificationService;
    }

    private int CustomerId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    private async Task<Cart> GetOrCreateCart(
        CancellationToken ct)
    {
        var cart = await _db.Carts
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .FirstOrDefaultAsync(
                x => x.UserId == CustomerId, ct);

        if (cart != null)
            return cart;

        cart = new Cart
        {
            UserId = CustomerId
        };

        _db.Carts.Add(cart);

        await _db.SaveChangesAsync(ct);

        return cart;
    }

    // GET CUSTOMER CART
    [HttpGet]
    public async Task<IActionResult> GetCart(
        CancellationToken ct)
    {
        var cart = await GetOrCreateCart(ct);

        return Ok(ToDto(cart));
    }

    // ADD PRODUCT
    [HttpPost("items")]
    public async Task<IActionResult> AddItem(
        AddCartItemRequest request,
        CancellationToken ct)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(
                x => x.Id == request.ProductId &&
                     x.IsActive, ct);

        if (product == null)
            return NotFound(new { message = "Product not found." });

        if (product.StockQuantity < request.Quantity)
            return BadRequest(new { message = "Insufficient stock." });

        var cart = await GetOrCreateCart(ct);

        var item = cart.Items.FirstOrDefault(
            x => x.ProductId == product.Id);

        if (item == null)
        {
            item = new CartItem
            {
                CartId = cart.Id,
                ProductId = product.Id,
                Quantity = request.Quantity
            };

            cart.Items.Add(item);
        }
        else
        {
            if (item.Quantity + request.Quantity >
                product.StockQuantity)
            {
                return BadRequest(new
                {
                    message = "Requested quantity exceeds stock."
                });
            }

            item.Quantity += request.Quantity;
        }

        cart.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Product added to cart.",
            cart = ToDto(cart)
        });
    }

    // UPDATE QUANTITY
    [HttpPut("items/{id:int}")]
    public async Task<IActionResult> UpdateItem(
        int id,
        UpdateCartItemRequest request,
        CancellationToken ct)
    {
        var cart = await GetOrCreateCart(ct);

        var item = cart.Items.FirstOrDefault(
            x => x.Id == id);

        if (item == null)
            return NotFound(new { message = "Cart item not found." });

        if (request.Quantity > item.Product.StockQuantity)
        {
            return BadRequest(new
            {
                message = "Requested quantity exceeds available stock."
            });
        }

        item.Quantity = request.Quantity;
        cart.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(ToDto(cart));
    }

    // REMOVE ITEM
    [HttpDelete("items/{id:int}")]
    public async Task<IActionResult> RemoveItem(
        int id,
        CancellationToken ct)
    {
        var cart = await GetOrCreateCart(ct);

        var item = cart.Items.FirstOrDefault(
            x => x.Id == id);

        if (item == null)
            return NotFound();

        _db.CartItems.Remove(item);

        cart.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(ToDto(cart));
    }

    // CHECKOUT

    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout(
        CheckoutRequest request,
        CancellationToken ct)
    {
        var cart = await GetOrCreateCart(ct);

        if (!cart.Items.Any())
        {
            return BadRequest(new
            {
                message = "Your cart is empty."
            });
        }

        decimal total = 0;

        var order = new Order
        {
            OrderNumber = $"PKB-{Guid.NewGuid():N}"
                .Substring(0, 15).ToUpperInvariant(),

            UserId = CustomerId,
            ShippingAddress = request.ShippingAddress.Trim(),
            PaymentMethod = "CashOnDelivery",
            Status = "Pending"
        };

        foreach (var cartItem in cart.Items)
        {
            var product = await _db.Products
                .FirstOrDefaultAsync(
                    x => x.Id == cartItem.ProductId &&
                         x.IsActive, ct);

            if (product == null ||
                product.StockQuantity < cartItem.Quantity)
            {
                return BadRequest(new
                {
                    message = $"{cartItem.Product.Name} is no longer available in the requested quantity."
                });
            }

            decimal subtotal =
                product.Price * cartItem.Quantity;

            total += subtotal;

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = cartItem.Quantity,
                Subtotal = subtotal
            });

            var previousStock = product.StockQuantity;

            product.StockQuantity -= cartItem.Quantity;

            await _notificationService.CheckInventoryThreshold(
                product.Name,
                product.SKU,
                previousStock,
                product.StockQuantity,
                product.MinimumStockLevel,
                ct,
                productId: product.Id);


            _db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id,
                PreviousQuantity =
        product.StockQuantity + cartItem.Quantity,

                ChangeQuantity = -cartItem.Quantity,

                NewQuantity = product.StockQuantity,

                MovementType = "Sale",

                Reason = $"Stock deducted for order {order.OrderNumber}",

                CreatedByUserId = CustomerId,

                CreatedAtUtc = DateTime.UtcNow
            });
        }

        order.TotalAmount = total;

        _db.Orders.Add(order);

        _db.CartItems.RemoveRange(cart.Items);

        // Save order first inside a transaction so order.Id is generated
        // before creating actionable notifications that link to this order.
        await using (var transaction = await _db.Database.BeginTransactionAsync(ct))
        {
            await _db.SaveChangesAsync(ct);

            // Customer notification
            _notificationService.AddNotification(
                CustomerId,
                "Order Placed Successfully",
                $"Your order {order.OrderNumber} has been placed successfully. Total amount: {order.TotalAmount:N2}.",
                "Order",
                actionUrl: $"/my-orders/{order.Id}",
                referenceId: order.Id,
                referenceType: "Order");

            // Admin notification
            await _notificationService.AddAdminNotification(
                "New Order Received",
                $"A new order {order.OrderNumber} has been placed. Order amount: {order.TotalAmount:N2}.",
                "Order",
                ct,
                actionUrl: $"/admin/orders/details/{order.Id}",
                referenceId: order.Id,
                referenceType: "Order");

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        // Send invoice email
        bool invoiceEmailSent = false;

        string? invoiceEmailError = null;

        try
        {
            await _invoiceEmailService.SendOrderInvoiceAsync(
                order.Id,
                ct);

            invoiceEmailSent = true;
        }
        catch (Exception ex)
        {
            invoiceEmailError = ex.ToString();

            _logger.LogError(
                ex,
                "Invoice email failed for order {OrderId}",
                order.Id);
        }

        return Ok(new
        {
            message = "Order placed successfully.",
            orderId = order.Id,
            orderNumber = order.OrderNumber,
            total = order.TotalAmount,

            invoiceEmailSent = invoiceEmailSent,

            invoiceMessage = invoiceEmailSent
        ? "Invoice sent to your email."
        : "Invoice email failed.",

            invoiceEmailError = invoiceEmailError
        });
    }


    private static CartDto ToDto(Cart cart)
    {
        return new CartDto
        {
            Items = cart.Items.Select(x => new CartItemDto
            {
                Id = x.Id,
                ProductId = x.ProductId,
                ProductName = x.Product.Name,
                ImageUrl = x.Product.ImageUrl,
                UnitPrice = x.Product.Price,
                Quantity = x.Quantity,
                Subtotal = x.Product.Price * x.Quantity
            }).ToList(),

            Total = cart.Items.Sum(
                x => x.Product.Price * x.Quantity)
        };
    }
}