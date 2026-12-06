
namespace NewProject.Api.Models.AdminManagement;

public class StockMovement
{
    public long Id { get; set; }

    public int ProductId { get; set; }

    public int PreviousQuantity { get; set; }

    public int ChangeQuantity { get; set; }

    public int NewQuantity { get; set; }

    public string MovementType { get; set; } = "Adjustment";

    public string Reason { get; set; } = "";

    public int? CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
