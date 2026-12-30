
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models.AdminManagement;
using NewProject.Api.Services;
using System.Security.Claims;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/admin/inventory")]
[Authorize(Roles = "Admin")]
public class AdminInventoryController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly NotificationService _notificationService;

    public AdminInventoryController(
        AppDbContext db,
        NotificationService notificationService)
    {
        _db = db;
        _notificationService = notificationService;
    }

    private int AdminId =>
        int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id) ? id : 0;

     
    // OVERVIEW
     

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(
        CancellationToken ct)
    {
        var products = _db.Products.AsNoTracking();

        var total = await products.CountAsync(ct);

        var outOfStock = await products
            .CountAsync(p => p.StockQuantity <= 0, ct);

        var lowStock = await products
            .CountAsync(p =>
                p.StockQuantity > 0 &&
                p.StockQuantity <= p.MinimumStockLevel, ct);

        var inStock = total - lowStock - outOfStock;

        var stockValue = await products
            .SumAsync(p =>
                (decimal?)(p.CostPrice * p.StockQuantity), ct) ?? 0;

        var retailValue = await products
            .SumAsync(p =>
                (decimal?)(p.Price * p.StockQuantity), ct) ?? 0;

        return Ok(new
        {
            TotalProducts = total,
            InStock = inStock,
            LowStock = lowStock,
            OutOfStock = outOfStock,
            StockValue = stockValue,
            RetailValue = retailValue
        });
    }

     
    // PRODUCT STOCK LIST
     

    [HttpGet("products")]
    public async Task<IActionResult> GetProducts(
        [FromQuery] string? filter,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(p =>
                p.Name.Contains(search) ||
                p.SKU.Contains(search));
        }

        if (filter == "low")
        {
            query = query.Where(p =>
                p.StockQuantity > 0 &&
                p.StockQuantity <= p.MinimumStockLevel);
        }
        else if (filter == "out")
        {
            query = query.Where(p => p.StockQuantity <= 0);
        }
        else if (filter == "in")
        {
            query = query.Where(p =>
                p.StockQuantity > p.MinimumStockLevel);
        }

        var total = await query.CountAsync(ct);

        var result = await query
            .OrderBy(p => p.StockQuantity)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.SKU,
                p.ImageUrl,
                Category = p.Category.Name,
                Brand = p.Brand.Name,
                p.StockQuantity,
                p.MinimumStockLevel,
                p.CostPrice,
                p.Price,
                StockValue = p.CostPrice * p.StockQuantity,

                StockStatus =
                    p.StockQuantity <= 0
                        ? "Out of Stock"
                        : p.StockQuantity <= p.MinimumStockLevel
                            ? "Low Stock"
                            : "In Stock"
            })
            .ToListAsync(ct);

        return Ok(new
        {
            Total = total,
            Page = page,
            PageSize = pageSize,
            Products = result
        });
    }

     
    // STOCK ADJUSTMENT
     

    [HttpPost("adjust")]
    public async Task<IActionResult> AdjustStock(
        StockAdjustmentRequest request,
        CancellationToken ct)
    {
        if (request.ProductId <= 0)
            return BadRequest(new { message = "Invalid product." });

        if (request.ChangeQuantity == 0)
            return BadRequest(new
            {
                message = "Quantity cannot be zero."
            });

        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new
            {
                message = "Adjustment reason is required."
            });

        if (Math.Abs((long)request.ChangeQuantity) > 100000)
            return BadRequest(new
            {
                message = "Adjustment quantity is too large."
            });

        var allowedTypes = new[]
        {
            "Adjustment",
            "Purchase",
            "Damage",
            "Correction"
        };

        if (!allowedTypes.Contains(request.MovementType))
            return BadRequest(new
            {
                message = "Invalid movement type."
            });

        await using var transaction =
            await _db.Database.BeginTransactionAsync(ct);

        // SQL Server row lock prevents concurrent adjustment
        // from reading the same previous stock value.
        var product = await _db.Products
            .FromSqlInterpolated(
                $"SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) WHERE Id = {request.ProductId}")
            .FirstOrDefaultAsync(ct);

        if (product == null)
            return NotFound(new { message = "Product not found." });

        var previous = product.StockQuantity;


        int updated;

        try
        {
            updated = checked(previous + request.ChangeQuantity);
        }
        catch (OverflowException)
        {
            return BadRequest(new
            {
                message = "Stock quantity overflow."
            });
        }

        if (updated < 0)
            return BadRequest(new
            {
                message = "Stock cannot be negative."
            });

        product.StockQuantity = updated;
        product.UpdatedAtUtc = DateTime.UtcNow;

        await _notificationService.CheckInventoryThreshold(
    product.Name,
    product.SKU,
    previous,
    updated,
    product.MinimumStockLevel,
    ct,
    productId: product.Id);

        _db.StockMovements.Add(new StockMovement
        {
            ProductId = product.Id,
            PreviousQuantity = previous,
            ChangeQuantity = request.ChangeQuantity,
            NewQuantity = updated,
            MovementType = request.MovementType,
            Reason = request.Reason.Trim(),
            CreatedByUserId = AdminId
        });

        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = AdminId,
            UserRole = "Admin",
            Action = "Stock Adjusted",
            Module = "Inventory",
            Description =
                $"{product.Name}: {previous} -> {updated}. {request.Reason}"
        });

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Ok(new
        {
            message = "Stock adjusted successfully.",
            product.Id,
            product.Name,
            PreviousStock = previous,
            ChangeQuantity = request.ChangeQuantity,
            CurrentStock = updated
        });
    }

     
    // STOCK HISTORY
     

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int? productId,
        [FromQuery] int page = 1,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);

        var query = _db.StockMovements
            .AsNoTracking()
            .AsQueryable();

        if (productId.HasValue)
            query = query.Where(x =>
                x.ProductId == productId.Value);

        var total = await query.CountAsync(ct);

        var history = await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * 50)
            .Take(50)
            .Join(
                _db.Products.AsNoTracking(),
                movement => movement.ProductId,
                product => product.Id,
                (movement, product) => new
                {
                    movement.Id,
                    movement.ProductId,
                    ProductName = product.Name,
                    product.SKU,
                    movement.PreviousQuantity,
                    movement.ChangeQuantity,
                    movement.NewQuantity,
                    movement.MovementType,
                    movement.Reason,
                    movement.CreatedByUserId,
                    movement.CreatedAtUtc
                })
            .ToListAsync(ct);

        return Ok(new
        {
            Total = total,
            Page = page,
            History = history
        });
    }
}

public class StockAdjustmentRequest
{
    public int ProductId { get; set; }

    public int ChangeQuantity { get; set; }

    public string MovementType { get; set; } = "Adjustment";

    public string Reason { get; set; } = "";
}
