
namespace NewProject.Ui.Models.Admin;

public class InventorySummaryDto
{
    public decimal TotalAssetValue { get; set; }

    public int TotalProducts { get; set; }

    public int InStockCount { get; set; }

    public int LowStockCount { get; set; }

    public int OutOfStockCount { get; set; }

    public int LowStockThreshold { get; set; }
}
