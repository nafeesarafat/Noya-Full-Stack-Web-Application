using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class ActivityLog
{
    public long Id { get; set; }

    public int? UserId { get; set; }

    [MaxLength(100)]
    public string UserName { get; set; } = "System";

    [MaxLength(30)]
    public string UserRole { get; set; } = "";

    [Required, MaxLength(100)]
    public string Action { get; set; } = "";

    [MaxLength(100)]
    public string Module { get; set; } = "";

    [MaxLength(1000)]
    public string Description { get; set; } = "";

    [MaxLength(50)]
    public string? IpAddress { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
