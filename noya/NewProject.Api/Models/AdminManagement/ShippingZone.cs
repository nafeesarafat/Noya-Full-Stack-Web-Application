using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class ShippingZone
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = "";

    [Required, MaxLength(150)]
    public string District { get; set; } = "";

    [MaxLength(150)]
    public string? Area { get; set; }

    public bool IsActive { get; set; } = true;
}
