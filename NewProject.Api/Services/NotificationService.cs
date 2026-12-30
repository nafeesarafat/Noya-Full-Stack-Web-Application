
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.Models.AdminManagement;

namespace NewProject.Api.Services;

public class NotificationService
{
    private readonly AppDbContext _db;

    public NotificationService(AppDbContext db)
    {
        _db = db;
    }

    // ==========================================
    // CUSTOMER NOTIFICATION
    // ==========================================

    public void AddNotification(
        int userId,
        string title,
        string message,
        string type = "Information",
        string? actionUrl = null,
        int? referenceId = null,
        string? referenceType = null)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            ActionUrl = actionUrl,
            ReferenceId = referenceId,
            ReferenceType = referenceType,
            IsRead = false,
            CreatedAtUtc = DateTime.UtcNow
        });
    }

    // ==========================================
    // ADMIN NOTIFICATION
    // ==========================================

    public async Task AddAdminNotification(
        string title,
        string message,
        string type = "Information",
        CancellationToken ct = default,
        string? actionUrl = null,
        int? referenceId = null,
        string? referenceType = null)
    {
        var adminIds = await _db.Users
            .AsNoTracking()
            .Where(x =>
                x.Role == "Admin" &&
                x.IsActive &&
                !x.IsDeleted)
            .Select(x => x.Id)
            .ToListAsync(ct);

        if (adminIds.Count == 0)
            return;

        var now = DateTime.UtcNow;

        foreach (var adminId in adminIds)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = adminId,
                Title = title,
                Message = message,
                Type = type,
                ActionUrl = actionUrl,
                ReferenceId = referenceId,
                ReferenceType = referenceType,
                IsRead = false,
                CreatedAtUtc = now
            });
        }
    }

    // ==========================================
    // INVENTORY THRESHOLD NOTIFICATION
    // ==========================================

    public async Task CheckInventoryThreshold(
        string productName,
        string sku,
        int previousStock,
        int currentStock,
        int minimumStock,
        CancellationToken ct = default,
        int? productId = null)
    {
        // Out of stock: notify only when crossing zero.
        if (previousStock > 0 && currentStock <= 0)
        {
            var outOfStockUrl = productId.HasValue && productId.Value > 0
                ? $"/products/form/{productId.Value}"
                : $"/admin/inventory?Filter=out&Search={Uri.EscapeDataString(sku)}";

            await AddAdminNotification(
                "Product Out of Stock",
                $"{productName} ({sku}) is now out of stock.",
                "Inventory",
                ct,
                actionUrl: outOfStockUrl,
                referenceId: productId,
                referenceType: productId.HasValue ? "Product" : null);

            return;
        }

        // Low stock: notify only when crossing minimum level.
        if (previousStock > minimumStock &&
            currentStock > 0 &&
            currentStock <= minimumStock)
        {
            var lowStockUrl = $"/admin/inventory?Filter=low&Search={Uri.EscapeDataString(sku)}";

            await AddAdminNotification(
                "Low Stock Alert",
                $"{productName} ({sku}) has only {currentStock} items remaining.",
                "Inventory",
                ct,
                actionUrl: lowStockUrl,
                referenceId: productId,
                referenceType: productId.HasValue ? "Product" : null);
        }
    }

    // ==========================================
    // GET SINGLE NOTIFICATION (OWNER SCOPED)
    // ==========================================

    public Task<Notification?> GetNotificationById(
        int notificationId,
        int userId,
        CancellationToken ct = default)
    {
        return _db.Notifications
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == notificationId &&
                     x.UserId == userId,
                ct);
    }

    // ==========================================
    // GET NOTIFICATIONS
    // ==========================================

    public async Task<List<Notification>> GetNotifications(
        int userId,
        bool unreadOnly = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.Notifications
            .AsNoTracking()
            .Where(x => x.UserId == userId);

        if (unreadOnly)
            query = query.Where(x => !x.IsRead);

        return await query
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
    }

    // ==========================================
    // UNREAD COUNT
    // ==========================================

    public Task<int> GetUnreadCount(
        int userId,
        CancellationToken ct = default)
    {
        return _db.Notifications.CountAsync(
            x => x.UserId == userId && !x.IsRead,
            ct);
    }

    // ==========================================
    // MARK SINGLE AS READ
    // ==========================================

    public async Task<bool> MarkAsRead(
        int notificationId,
        int userId,
        CancellationToken ct = default)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(
                x => x.Id == notificationId &&
                     x.UserId == userId,
                ct);

        if (notification == null)
            return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _db.SaveChangesAsync(ct);
        }

        return true;
    }

    // ==========================================
    // MARK ALL AS READ
    // ==========================================

    public async Task MarkAllAsRead(
        int userId,
        CancellationToken ct = default)
    {
        await _db.Notifications
            .Where(x =>
                x.UserId == userId &&
                !x.IsRead)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.IsRead, true),
                ct);
    }

    // ==========================================
    // DELETE SINGLE
    // ==========================================

    public async Task<bool> DeleteNotification(
        int notificationId,
        int userId,
        CancellationToken ct = default)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(
                x => x.Id == notificationId &&
                     x.UserId == userId,
                ct);

        if (notification == null)
            return false;

        _db.Notifications.Remove(notification);

        await _db.SaveChangesAsync(ct);

        return true;
    }

    // ==========================================
    // DELETE ALL READ
    // ==========================================

    public async Task DeleteReadNotifications(
        int userId,
        CancellationToken ct = default)
    {
        await _db.Notifications
            .Where(x =>
                x.UserId == userId &&
                x.IsRead)
            .ExecuteDeleteAsync(ct);
    }
}
