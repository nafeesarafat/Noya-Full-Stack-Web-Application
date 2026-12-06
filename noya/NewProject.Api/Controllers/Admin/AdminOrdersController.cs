
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models;
using NewProject.Api.Models.AdminManagement;
using System.Security.Claims;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/admin/orders")]
[Authorize(Roles = "Admin")]
public class AdminOrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminOrdersController(AppDbContext db)
    {
        _db = db;
    }

    private int AdminId =>
        int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id) ? id : 0;

    private static readonly string[] ValidStatuses =
    {
        "Pending",
        "Confirmed",
        "Processing",
        "Shipped",
        "Delivered",
        "Cancelled",
        "Returned"
    };

    // =========================================
    // GET ALL ORDERS
    // GET api/admin/orders
    // =========================================

    [HttpGet]
    public async Task<IActionResult> GetOrders(
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(o => o.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(o =>
                o.OrderNumber.Contains(search) ||
                o.User.FullName.Contains(search) ||
                o.User.Email.Contains(search));
        }

        var total = await query.CountAsync(ct);

        var orders = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                o.UserId,
                CustomerName = o.User.FullName,
                CustomerEmail = o.User.Email,
                CustomerPhone = o.User.PhoneNumber,
                o.TotalAmount,
                o.Status,
                o.PaymentMethod,
                o.ShippingAddress,
                o.CreatedAtUtc,
                ItemCount = o.Items.Sum(i => i.Quantity)
            })
            .ToListAsync(ct);

        return Ok(new
        {
            Total = total,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling(
                total / (double)pageSize),
            Orders = orders
        });
    }

    // =========================================
    // ORDER STATISTICS
    // =========================================

    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics(
        CancellationToken ct)
    {
        var orders = _db.Orders.AsNoTracking();

        var total = await orders.CountAsync(ct);

        var pending = await orders.CountAsync(
            x => x.Status == "Pending", ct);

        var confirmed = await orders.CountAsync(
            x => x.Status == "Confirmed", ct);

        var processing = await orders.CountAsync(
            x => x.Status == "Processing", ct);

        var shipped = await orders.CountAsync(
            x => x.Status == "Shipped", ct);

        var delivered = await orders.CountAsync(
            x => x.Status == "Delivered" ||
                 x.Status == "Completed", ct);

        var cancelled = await orders.CountAsync(
            x => x.Status == "Cancelled", ct);

        var returned = await orders.CountAsync(
            x => x.Status == "Returned", ct);

        var revenue = await orders
            .Where(x =>
                x.Status != "Cancelled" &&
                x.Status != "Returned")
            .SumAsync(x => (decimal?)x.TotalAmount, ct) ?? 0;

        return Ok(new
        {
            Total = total,
            Pending = pending,
            Confirmed = confirmed,
            Processing = processing,
            Shipped = shipped,
            Delivered = delivered,
            Cancelled = cancelled,
            Returned = returned,
            Revenue = revenue
        });
    }

    // =========================================
    // ORDER DETAILS
    // =========================================

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOrder(
        int id,
        CancellationToken ct)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (order == null)
            return NotFound(new
            {
                message = "Order not found."
            });

        var shipment = await _db.Shipments
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.OrderId == id, ct);

        var events = shipment == null
            ? new List<ShipmentEvent>()
            : await _db.ShipmentEvents
                .AsNoTracking()
                .Where(e => e.ShipmentId == shipment.Id)
                .OrderByDescending(e => e.CreatedAtUtc)
                .ToListAsync(ct);

        var refunds = await _db.RefundRequests
            .AsNoTracking()
            .Where(r => r.OrderId == id)
            .OrderByDescending(r => r.RequestedAtUtc)
            .ToListAsync(ct);

        return Ok(new
        {
            order.Id,
            order.OrderNumber,
            order.UserId,
            CustomerName = order.User.FullName,
            CustomerEmail = order.User.Email,
            CustomerPhone = order.User.PhoneNumber,
            order.TotalAmount,
            order.Status,
            order.PaymentMethod,
            order.ShippingAddress,
            order.CreatedAtUtc,

            Items = order.Items.Select(i => new
            {
                i.ProductId,
                i.ProductName,
                i.UnitPrice,
                i.Quantity,
                i.Subtotal
            }),

            Shipment = shipment,

            TrackingHistory = events,

            RefundRequests = refunds
        });
    }

    // =========================================
    // UPDATE ORDER STATUS
    // =========================================

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        UpdateOrderStatusRequest request,
        CancellationToken ct)
    {
        if (!ValidStatuses.Contains(request.Status))
            return BadRequest(new
            {
                message = "Invalid order status."
            });

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (order == null)
            return NotFound(new
            {
                message = "Order not found."
            });

        var oldStatus = order.Status;
        var newStatus = request.Status;

        if (oldStatus == newStatus)
            return Ok(new
            {
                message = "Order status is unchanged."
            });

        // Prevent moving backwards or changing terminal orders.
        var allowedTransitions = new Dictionary<string, string[]>
        {
            ["Pending"] = ["Confirmed", "Cancelled"],
            ["Confirmed"] = ["Processing", "Cancelled"],
            ["Processing"] = ["Shipped", "Cancelled"],
            ["Shipped"] = ["Delivered", "Returned"],
            ["Delivered"] = ["Returned"],
            ["Cancelled"] = [],
            ["Returned"] = []
        };

        if (!allowedTransitions.TryGetValue(
                oldStatus, out var nextStatuses) ||
            !nextStatuses.Contains(newStatus))
        {
            return Conflict(new
            {
                message = $"Cannot change order from {oldStatus} to {newStatus}."
            });
        }

        var shipment = await _db.Shipments
            .FirstOrDefaultAsync(s => s.OrderId == id, ct);

        if (newStatus == "Shipped" && shipment == null)
        {
            return BadRequest(new
            {
                message = "Create a shipment before marking the order as shipped."
            });
        }

        // Restore stock exactly once when an order is cancelled.
        if (newStatus == "Cancelled")
        {
            foreach (var item in order.Items)
            {
                if (!item.ProductId.HasValue)
                    continue;

                var product = await _db.Products
                    .FirstOrDefaultAsync(
                        p => p.Id == item.ProductId.Value, ct);

                if (product == null)
                    continue;

                var previous = product.StockQuantity;
                var updated = checked(previous + item.Quantity);

                product.StockQuantity = updated;
                product.UpdatedAtUtc = DateTime.UtcNow;

                _db.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    PreviousQuantity = previous,
                    ChangeQuantity = item.Quantity,
                    NewQuantity = updated,
                    MovementType = "OrderCancellation",
                    Reason = $"Restocked from cancelled order {order.OrderNumber}",
                    CreatedByUserId = AdminId
                });
            }
        }

        order.Status = newStatus;

        if (shipment != null)
        {
            if (newStatus == "Delivered")
            {
                shipment.Status = "Delivered";
                shipment.DeliveredAtUtc = DateTime.UtcNow;
            }
            else if (newStatus == "Cancelled")
            {
                shipment.Status = "Cancelled";
            }

            if (newStatus == "Delivered" ||
                newStatus == "Cancelled")
            {
                _db.ShipmentEvents.Add(new ShipmentEvent
                {
                    ShipmentId = shipment.Id,
                    Status = shipment.Status,
                    Description = $"Order status changed to {newStatus}"
                });
            }
        }

        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = AdminId,
            UserName = User.Identity?.Name ?? "Administrator",
            UserRole = "Admin",
            Action = "Order Status Updated",
            Module = "Orders",
            Description =
                $"{order.OrderNumber}: {oldStatus} -> {newStatus}"
        });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Ok(new
        {
            message = "Order status updated successfully.",
            order.Id,
            order.OrderNumber,
            PreviousStatus = oldStatus,
            CurrentStatus = newStatus
        });
    }

    // =========================================
    // AVAILABLE SHIPPING METHODS
    // =========================================

    [HttpGet("shipping-methods")]
    public async Task<IActionResult> GetShippingMethods(
        CancellationToken ct)
    {
        var methods = await _db.ShippingMethods
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync(ct);

        return Ok(methods);
    }

    // =========================================
    // CREATE SHIPMENT
    // =========================================

    [HttpPost("{id:int}/shipment")]
    public async Task<IActionResult> CreateShipment(
        int id,
        CreateShipmentRequest request,
        CancellationToken ct)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var order = await _db.Orders
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (order == null)
            return NotFound(new { message = "Order not found." });

        if (order.Status != "Confirmed" &&
            order.Status != "Processing")
        {
            return Conflict(new
            {
                message = "Only confirmed or processing orders can be shipped."
            });
        }

        var existing = await _db.Shipments
            .AnyAsync(s => s.OrderId == id, ct);

        if (existing)
            return Conflict(new
            {
                message = "Shipment already exists for this order."
            });

        var method = await _db.ShippingMethods
            .FirstOrDefaultAsync(
                x => x.Id == request.ShippingMethodId &&
                     x.IsActive, ct);

        if (method == null)
            return BadRequest(new
            {
                message = "Invalid shipping method."
            });

        var trackingNumber =
            $"NOYA-{Guid.NewGuid():N}".Substring(0, 20).ToUpperInvariant();

        var shipment = new Shipment
        {
            OrderId = order.Id,
            ShippingMethodId = method.Id,
            TrackingNumber = trackingNumber,
            Status = "Preparing",
            EstimatedDeliveryUtc = DateTime.UtcNow.AddDays(
                Math.Clamp(method.EstimatedDeliveryDays, 1, 60)),
            TrackingNotes = request.Notes
        };

        _db.Shipments.Add(shipment);

        _db.ShipmentEvents.Add(new ShipmentEvent
        {
            Shipment = shipment,
            Status = "Preparing",
            Description = "Shipment created and preparing for dispatch."
        });

        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = AdminId,
            UserRole = "Admin",
            Action = "Shipment Created",
            Module = "Orders",
            Description = $"Shipment created for {order.OrderNumber}"
        });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Ok(new
        {
            message = "Shipment created successfully.",
            shipment.Id,
            shipment.TrackingNumber,
            shipment.Status,
            shipment.EstimatedDeliveryUtc
        });
    }

    // =========================================
    // UPDATE SHIPMENT TRACKING
    // =========================================

    [HttpPut("shipment/{shipmentId:int}/tracking")]
    public async Task<IActionResult> UpdateTracking(
        int shipmentId,
        UpdateTrackingRequest request,
        CancellationToken ct)
    {
        var valid = new[]
        {
            "Preparing",
            "PickedUp",
            "InTransit",
            "OutForDelivery",
            "Delivered",
            "Cancelled"
        };

        if (!valid.Contains(request.Status))
            return BadRequest(new
            {
                message = "Invalid shipment status."
            });

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        var shipment = await _db.Shipments
            .FirstOrDefaultAsync(x => x.Id == shipmentId, ct);

        if (shipment == null)
            return NotFound(new
            {
                message = "Shipment not found."
            });

        var order = await _db.Orders
            .FirstOrDefaultAsync(
                x => x.Id == shipment.OrderId, ct);

        if (order == null)
            return NotFound();

        if (shipment.Status == "Delivered" ||
            shipment.Status == "Cancelled")
        {
            return Conflict(new
            {
                message = "This shipment is already in a terminal state."
            });
        }

        shipment.Status = request.Status;

        if (request.Status == "PickedUp" &&
            !shipment.ShippedAtUtc.HasValue)
        {
            shipment.ShippedAtUtc = DateTime.UtcNow;
        }

        if (request.Status == "Delivered")
        {
            shipment.DeliveredAtUtc = DateTime.UtcNow;
            order.Status = "Delivered";
        }
        else if (request.Status == "PickedUp" ||
                 request.Status == "InTransit" ||
                 request.Status == "OutForDelivery")
        {
            order.Status = "Shipped";
        }
        else if (request.Status == "Cancelled")
        {
            order.Status = "Cancelled";

            foreach (var item in await _db.OrderItems
                .Where(x => x.OrderId == order.Id)
                .ToListAsync(ct))
            {
                if (!item.ProductId.HasValue)
                    continue;

                var product = await _db.Products
                    .FirstOrDefaultAsync(
                        x => x.Id == item.ProductId.Value, ct);

                if (product == null)
                    continue;

                var previous = product.StockQuantity;
                var updated = checked(previous + item.Quantity);

                product.StockQuantity = updated;

                _db.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    PreviousQuantity = previous,
                    ChangeQuantity = item.Quantity,
                    NewQuantity = updated,
                    MovementType = "OrderCancellation",
                    Reason = $"Shipment cancellation for {order.OrderNumber}",
                    CreatedByUserId = AdminId
                });
            }
        }

        _db.ShipmentEvents.Add(new ShipmentEvent
        {
            ShipmentId = shipment.Id,
            Status = request.Status,
            Description = request.Description ?? request.Status,
            Location = request.Location ?? ""
        });

        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = AdminId,
            UserRole = "Admin",
            Action = "Shipment Updated",
            Module = "Shipping",
            Description = $"{shipment.TrackingNumber}: {request.Status}"
        });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Ok(new
        {
            message = "Tracking updated successfully.",
            shipment.TrackingNumber,
            shipment.Status
        });
    }

    // =========================================
    // TRACKING HISTORY
    // =========================================

    [HttpGet("shipment/{shipmentId:int}/history")]
    public async Task<IActionResult> TrackingHistory(
        int shipmentId,
        CancellationToken ct)
    {
        var history = await _db.ShipmentEvents
            .AsNoTracking()
            .Where(x => x.ShipmentId == shipmentId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(ct);

        return Ok(history);
    }

    // =========================================
    // REFUND REQUESTS
    // =========================================

    [HttpGet("refunds")]
    public async Task<IActionResult> GetRefunds(
        [FromQuery] string? status,
        CancellationToken ct)
    {
        var query = _db.RefundRequests
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(x => x.Status == status);

        var refunds = await query
            .OrderByDescending(x => x.RequestedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.OrderId,
                OrderNumber = _db.Orders
                    .Where(o => o.Id == x.OrderId)
                    .Select(o => o.OrderNumber)
                    .FirstOrDefault(),
                CustomerName = _db.Users
                    .Where(u => u.Id == x.UserId)
                    .Select(u => u.FullName)
                    .FirstOrDefault(),
                x.Amount,
                x.Reason,
                x.Status,
                x.AdminNote,
                x.RequestedAtUtc
            })
            .ToListAsync(ct);

        return Ok(refunds);
    }

    [HttpPut("refunds/{id:int}")]
    public async Task<IActionResult> ReviewRefund(
        int id,
        ReviewRefundRequest request,
        CancellationToken ct)
    {
        if (request.Status != "Approved" &&
            request.Status != "Rejected")
        {
            return BadRequest(new
            {
                message = "Status must be Approved or Rejected."
            });
        }

        var refund = await _db.RefundRequests
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (refund == null)
            return NotFound();

        if (refund.Status != "Pending")
            return Conflict(new
            {
                message = "This refund request has already been reviewed."
            });

        refund.Status = request.Status;
        refund.AdminNote = request.AdminNote;
        refund.ProcessedAtUtc = DateTime.UtcNow;

        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = AdminId,
            UserRole = "Admin",
            Action = "Refund Reviewed",
            Module = "Orders",
            Description = $"Refund #{refund.Id}: {refund.Status}"
        });

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            message = "Refund request reviewed.",
            refund.Status
        });
    }
}

// =========================================
// REQUEST DTOs
// =========================================

public class UpdateOrderStatusRequest
{
    public string Status { get; set; } = "";
}

public class CreateShipmentRequest
{
    public int ShippingMethodId { get; set; }

    public string? Notes { get; set; }
}

public class UpdateTrackingRequest
{
    public string Status { get; set; } = "";

    public string? Description { get; set; }

    public string? Location { get; set; }
}

public class ReviewRefundRequest
{
    public string Status { get; set; } = "";

    public string? AdminNote { get; set; }
}
