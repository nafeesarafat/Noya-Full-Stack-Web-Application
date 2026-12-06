using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.DTOs;
using NewProject.Api.Models.AdminManagement;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = "Customer")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    public OrdersController(AppDbContext db)
    {
        _db = db;
    }

    private int CustomerId =>
        int.Parse(User.FindFirstValue(
            ClaimTypes.NameIdentifier)!);

    // CUSTOMER ORDER HISTORY
    [HttpGet]
    public async Task<IActionResult> GetMyOrders(
        CancellationToken ct)
    {
        var orders = await _db.Orders
            .AsNoTracking()
            .Where(x => x.UserId == CustomerId)
            .Include(x => x.Items)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(ct);

        return Ok(orders.Select(ToDto));
    }

    // SINGLE ORDER DETAILS
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOrder(
        int id,
        CancellationToken ct)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefaultAsync(
                x => x.Id == id &&
                     x.UserId == CustomerId, ct);

        if (order == null)
            return NotFound(new
            {
                message = "Order not found."
            });

        return Ok(ToDto(order));
    }


    // Order Refund

    [HttpPost("{id:int}/refund")]
    public async Task<IActionResult> RequestRefund(
    int id,
    CustomerRefundRequest request,
    CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new
            {
                message = "Refund reason is required."
            });

        if (request.Reason.Length > 1000)
            return BadRequest(new
            {
                message = "Refund reason is too long."
            });

        var order = await _db.Orders
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.UserId == CustomerId, ct);

        if (order == null)
            return NotFound(new
            {
                message = "Order not found."
            });

        if (order.Status != "Delivered")
            return BadRequest(new
            {
                message = "Only delivered orders can be submitted for refund."
            });

        var existing = await _db.RefundRequests
            .AnyAsync(x =>
                x.OrderId == id &&
                (x.Status == "Pending" ||
                 x.Status == "Approved"), ct);

        if (existing)
            return Conflict(new
            {
                message = "An active refund request already exists."
            });

        _db.RefundRequests.Add(new RefundRequest
        {
            OrderId = order.Id,
            UserId = CustomerId,
            Amount = order.TotalAmount,
            Reason = request.Reason.Trim(),
            Status = "Pending"
        });

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Refund request submitted successfully."
        });
    }

    public class CustomerRefundRequest
    {
        public string Reason { get; set; } = "";
    }


    //Customer tracking api

    [HttpGet("{id:int}/tracking")]
    public async Task<IActionResult> GetTracking(
    int id,
    CancellationToken ct)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.UserId == CustomerId, ct);

        if (order == null)
            return NotFound();

        var shipment = await _db.Shipments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.OrderId == id, ct);

        if (shipment == null)
            return NotFound(new
            {
                message = "Shipment has not been created."
            });

        var events = await _db.ShipmentEvents
            .AsNoTracking()
            .Where(x => x.ShipmentId == shipment.Id)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(ct);

        return Ok(new
        {
            shipment.TrackingNumber,
            shipment.Status,
            shipment.ShippedAtUtc,
            shipment.EstimatedDeliveryUtc,
            shipment.DeliveredAtUtc,
            History = events
        });
    }

    private static OrderDto ToDto(
        NewProject.Api.Models.Order order)
    {
        return new OrderDto
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            TotalAmount = order.TotalAmount,
            Status = order.Status,
            PaymentMethod = order.PaymentMethod,
            ShippingAddress = order.ShippingAddress,
            CreatedAtUtc = order.CreatedAtUtc,

            Items = order.Items.Select(x => new OrderItemDto
            {
                ProductId = x.ProductId,
                ProductName = x.ProductName,
                UnitPrice = x.UnitPrice,
                Quantity = x.Quantity,
                Subtotal = x.Subtotal
            }).ToList()
        };
    }
}