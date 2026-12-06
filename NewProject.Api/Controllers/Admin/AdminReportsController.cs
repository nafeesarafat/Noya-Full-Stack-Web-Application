
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;

namespace NewProject.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/reports")]
[Authorize(Roles = "Admin")]
public class AdminReportsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminReportsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        CancellationToken ct)
    {
        var orders = _db.Orders.AsNoTracking();

        var totalOrders = await orders.CountAsync(ct);

        var deliveredOrders = await orders.CountAsync(
            x => x.Status == "Delivered" ||
                 x.Status == "Completed", ct);

        var pendingOrders = await orders.CountAsync(
            x => x.Status == "Pending", ct);

        var cancelledOrders = await orders.CountAsync(
            x => x.Status == "Cancelled", ct);

        var revenue = await orders
            .Where(x =>
                x.Status != "Cancelled" &&
                x.Status != "Returned")
            .SumAsync(x => (decimal?)x.TotalAmount, ct) ?? 0;

        var totalCustomers = await _db.Users
            .CountAsync(x =>
                x.Role == "Customer" &&
                !x.IsDeleted, ct);

        return Ok(new
        {
            TotalOrders = totalOrders,
            DeliveredOrders = deliveredOrders,
            PendingOrders = pendingOrders,
            CancelledOrders = cancelledOrders,
            TotalRevenue = revenue,
            TotalCustomers = totalCustomers
        });
    }

    [HttpGet("sales")]
    public async Task<IActionResult> GetSales(
        [FromQuery] int days = 30,
        CancellationToken ct = default)
    {
        days = Math.Clamp(days, 7, 365);

        var startDate = DateTime.UtcNow.Date
            .AddDays(-(days - 1));

        var sales = await _db.Orders
            .AsNoTracking()
            .Where(x =>
                x.CreatedAtUtc >= startDate &&
                x.Status != "Cancelled" &&
                x.Status != "Returned")
            .GroupBy(x => x.CreatedAtUtc.Date)
            .Select(group => new
            {
                Date = group.Key,
                Orders = group.Count(),
                Revenue = group.Sum(x => x.TotalAmount)
            })
            .OrderBy(x => x.Date)
            .ToListAsync(ct);

        return Ok(new
        {
            PeriodDays = days,
            StartDate = startDate,
            EndDate = DateTime.UtcNow.Date,
            Sales = sales
        });
    }

    [HttpGet("top-products")]
    public async Task<IActionResult> GetTopProducts(
        [FromQuery] int take = 10,
        CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 50);

        var report = await _db.Orders
    .GroupBy(x => x.Status)
    .Select(group => new
    {
        Status = group.Key,
        TotalOrders = group.Count(),
        TotalAmount = group.Sum(x => x.TotalAmount)
    })
    .OrderByDescending(x => x.TotalOrders)
    .ToListAsync(ct);

        return Ok(report);
    }
}
