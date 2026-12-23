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
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var tomorrow = today.AddDays(1);
        var currentMonth = new DateTime(
            now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var firstYear = new DateTime(
            now.Year - 4, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        var orders = _db.Orders.AsNoTracking();
        var allTimeTotalOrders = await orders.CountAsync(ct);
        var currentMonthOrders = await orders.CountAsync(o =>
            o.CreatedAtUtc >= currentMonth &&
            o.CreatedAtUtc < currentMonth.AddMonths(1), ct);
        var currentPendingOrders = await orders.CountAsync(o =>
            o.Status.ToLower() == "pending", ct);
        var currentCompletedOrders = await orders.CountAsync(o =>
            o.Status.ToLower() == "delivered" ||
            o.Status.ToLower() == "completed", ct);

        var chartOrders = await orders
            .Where(o =>
                o.CreatedAtUtc >= firstYear &&
                o.CreatedAtUtc < tomorrow)
            .Select(o => new
            {
                o.CreatedAtUtc,
                o.Status
            })
            .ToListAsync(ct);

        List<object> BuildBuckets(
            DateTime firstBucket,
            int bucketCount,
            Func<DateTime, DateTime> nextBucket,
            string labelFormat)
        {
            var result = new List<object>(bucketCount);

            for (var i = 0; i < bucketCount; i++)
            {
                var bucketStart = firstBucket;
                for (var step = 0; step < i; step++)
                    bucketStart = nextBucket(bucketStart);

                var bucketEnd = nextBucket(bucketStart);
                var bucketOrders = chartOrders
                    .Where(o =>
                        o.CreatedAtUtc >= bucketStart &&
                        o.CreatedAtUtc < bucketEnd)
                    .ToList();

                result.Add(new
                {
                    PeriodStart = bucketStart,
                    Label = bucketStart.ToString(
                        labelFormat,
                        System.Globalization.CultureInfo.InvariantCulture),
                    Orders = bucketOrders.Count,
                    PendingOrders = bucketOrders.Count(o =>
                        string.Equals(o.Status, "Pending", StringComparison.OrdinalIgnoreCase)),
                    CompletedOrders = bucketOrders.Count(o =>
                        string.Equals(o.Status, "Delivered", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(o.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                });
            }

            return result;
        }

        var daily = BuildBuckets(today.AddDays(-29), 30,
            date => date.AddDays(1), "MMM d");
        var monthly = BuildBuckets(currentMonth.AddMonths(-11), 12,
            date => date.AddMonths(1), "MMM yy");
        var sixMonths = BuildBuckets(currentMonth.AddMonths(-5), 6,
            date => date.AddMonths(1), "MMM");
        var yearly = BuildBuckets(firstYear, 5,
            date => date.AddYears(1), "yyyy");

        return Ok(new
        {
            Daily = daily,
            Monthly = monthly,
            SixMonths = sixMonths,
            Yearly = yearly,
            Summary = new
            {
                CurrentMonthOrders = currentMonthOrders,
                AllTimeTotalOrders = allTimeTotalOrders,
                CurrentPendingOrders = currentPendingOrders,
                CurrentCompletedOrders = currentCompletedOrders
            }
        });
    }

}
