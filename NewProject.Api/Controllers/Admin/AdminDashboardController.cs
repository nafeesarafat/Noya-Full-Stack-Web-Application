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




    [HttpGet("order-analytics")]
    public async Task<IActionResult> GetOrderAnalytics(
        [FromQuery] int months = 12,
        CancellationToken ct = default)
    {
        // Keep the requested range within safe limits.
        months = Math.Clamp(months, 3, 24);

        var now = DateTime.UtcNow;

        var currentMonth = new DateTime(
            now.Year,
            now.Month,
            1,
            0, 0, 0,
            DateTimeKind.Utc);

        var startMonth = currentMonth.AddMonths(-(months - 1));

        // Fetch only the fields needed for analytics.
        // Status is the current order status.
        var orders = await _db.Orders
            .AsNoTracking()
            .Where(o => o.CreatedAtUtc < currentMonth.AddMonths(1))
            .Select(o => new
            {
                o.CreatedAtUtc,
                o.Status
            })
            .ToListAsync(ct);


        var result = new List<object>();

        // Current summary statistics.
        // These are independent of the selected chart period.
        var allTimeTotalOrders = orders.Count;

        var currentMonthOrders = orders.Count(o =>
            o.CreatedAtUtc >= currentMonth &&
            o.CreatedAtUtc < currentMonth.AddMonths(1));

        var currentPendingOrders = orders.Count(o =>
            string.Equals(
                o.Status,
                "Pending",
                StringComparison.OrdinalIgnoreCase));

        var currentCompletedOrders = orders.Count(o =>
            string.Equals(
                o.Status,
                "Delivered",
                StringComparison.OrdinalIgnoreCase)
            ||
            string.Equals(
                o.Status,
                "Completed",
                StringComparison.OrdinalIgnoreCase));

        // Historical cumulative count before displayed period.
        var cumulativeOrders = orders.Count(
            o => o.CreatedAtUtc < startMonth);


        for (var i = 0; i < months; i++)
        {
            var monthStart = startMonth.AddMonths(i);
            var nextMonth = monthStart.AddMonths(1);

            var monthOrders = orders
                .Where(o =>
                    o.CreatedAtUtc >= monthStart &&
                    o.CreatedAtUtc < nextMonth)
                .ToList();

            var monthlyOrders = monthOrders.Count;

            var pendingOrders = monthOrders.Count(o =>
                string.Equals(
                    o.Status,
                    "Pending",
                    StringComparison.OrdinalIgnoreCase));

            var completedOrders = monthOrders.Count(o =>
                string.Equals(
                    o.Status,
                    "Delivered",
                    StringComparison.OrdinalIgnoreCase)
                ||
                string.Equals(
                    o.Status,
                    "Completed",
                    StringComparison.OrdinalIgnoreCase));

            cumulativeOrders += monthlyOrders;


            result.Add(new
            {
                // Historical chart data
                Month = monthStart.ToString("MMM"),
                Year = monthStart.Year,

                MonthlyOrders = monthlyOrders,
                TotalOrders = cumulativeOrders,
                PendingOrders = pendingOrders,
                CompletedOrders = completedOrders,

                // Current summary card data
                CurrentMonthOrders = currentMonthOrders,
                AllTimeTotalOrders = allTimeTotalOrders,
                CurrentPendingOrders = currentPendingOrders,
                CurrentCompletedOrders = currentCompletedOrders
            });

        }

        return Ok(result);
    }

}
