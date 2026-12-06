namespace NewProject.Api.Models.AdminManagement;

public class DeliveryCharge
{
    public int Id { get; set; }

    public int ShippingMethodId { get; set; }

    public ShippingMethod ShippingMethod { get; set; } = null!;

    public int ShippingZoneId { get; set; }

    public ShippingZone ShippingZone { get; set; } = null!;

    public decimal Charge { get; set; }

    public decimal? FreeShippingMinimum { get; set; }

    public bool IsActive { get; set; } = true;
}
