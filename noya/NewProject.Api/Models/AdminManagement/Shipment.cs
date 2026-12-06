
using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class Shipment
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int ShippingMethodId { get; set; }

    [Required, MaxLength(100)]
    public string TrackingNumber { get; set; } = "";

    [MaxLength(30)]
    public string Status { get; set; } = "Preparing";

    public DateTime? ShippedAtUtc { get; set; }

    public DateTime? EstimatedDeliveryUtc { get; set; }

    public DateTime? DeliveredAtUtc { get; set; }

    public string? TrackingNotes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class ShipmentEvent
{
    public long Id { get; set; }

    public int ShipmentId { get; set; }

    [MaxLength(30)]
    public string Status { get; set; } = "";

    [MaxLength(500)]
    public string Description { get; set; } = "";

    [MaxLength(150)]
    public string Location { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Shipment Shipment { get; set; } = null!;
}
