using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.DTOs;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/admin/dashboard")]
[Authorize(Roles = "Admin")]
public class AdminDashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminDashboardController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetDashboard(
        CancellationToken ct)
    {
        var products = _db.Products.AsNoTracking();
        var orders = _db.Orders.AsNoTracking();

        var totalProducts = await products.CountAsync(ct);

        var activeProducts = await products
            .CountAsync(p => p.IsActive, ct);

        var inactiveProducts =
            totalProducts - activeProducts;

        var totalCustomers = await _db.Users
            .AsNoTracking()
            .CountAsync(u => u.Role == "Customer", ct);

        var totalOrders = await orders.CountAsync(ct);

        var pendingOrders = await orders
            .CountAsync(o => o.Status == "Pending", ct);


        var completedOrders = await orders
            .CountAsync(o =>
                o.Status == "Delivered" ||
                o.Status == "Completed", ct);

        // Exclude cancelled and returned orders.
        var totalRevenue = await orders
            .Where(o =>
                o.Status != "Cancelled" &&
                o.Status != "Returned")
            .Select(o => (decimal?)o.TotalAmount)
            .SumAsync(ct) ?? 0;


        // Latest orders with customer information.
        var recentOrders = await orders
            .Include(o => o.User)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(6)
            .Select(o => new
            {
                o.Id,
                o.OrderNumber,
                CustomerName = o.User.FullName,
                o.TotalAmount,
                o.Status,
                o.CreatedAtUtc
            })
            .ToListAsync(ct);

        return Ok(new
        {
            TotalProducts = totalProducts,
            ActiveProducts = activeProducts,
            InactiveProducts = inactiveProducts,

            TotalCustomers = totalCustomers,
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            CompletedOrders = completedOrders,

            TotalRevenue = totalRevenue,

            RecentOrders = recentOrders
        });
    }

    [HttpGet("inventory-summary")]
    public async Task<IActionResult> GetInventorySummary(
        CancellationToken ct)
    {
        const int lowStockThreshold = 10;

        var products = _db.Products.AsNoTracking();

        var totalProducts = await products.CountAsync(ct);

        var outOfStockCount = await products
            .CountAsync(p => p.StockQuantity == 0, ct);

        var lowStockCount = await products
            .CountAsync(p => p.StockQuantity > 0 &&
            p.StockQuantity <= p.MinimumStockLevel, ct);

        var inStockCount = totalProducts - lowStockCount - outOfStockCount;

        var totalAssetValue = await products
            .SumAsync(p => (decimal?)p.Price * p.StockQuantity, ct)
            ?? 0;

        return Ok(new InventorySummaryDto
        {
            TotalAssetValue = totalAssetValue,
            TotalProducts = totalProducts,
            InStockCount = inStockCount,
            LowStockCount = lowStockCount,
            OutOfStockCount = outOfStockCount,
            LowStockThreshold = lowStockThreshold
        });
    }

}
