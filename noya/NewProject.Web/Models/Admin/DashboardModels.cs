namespace NewProject.Ui.Models.Admin;

public class DashboardData
{
    public int TotalProducts { get; set; }
    public int ActiveProducts { get; set; }
    public int InactiveProducts { get; set; }

    public int TotalCustomers { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int CompletedOrders { get; set; }

    public decimal TotalRevenue { get; set; }

    public List<RecentOrderItem> RecentOrders { get; set; }
        = [];
}

public class RecentOrderItem
{
    public int Id { get; set; }

    public string OrderNumber { get; set; } = "";

    public string CustomerName { get; set; } = "";

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; }
}
