
using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class ShippingMethod
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string Description { get; set; } = "";

    public decimal BaseCharge { get; set; }

    public int EstimatedDeliveryDays { get; set; } = 3;

    public bool IsActive { get; set; } = true;
}
