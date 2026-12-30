using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class Notification
{
    public int Id { get; set; }

    // Notification recipient
    public int? UserId { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = "";

    [Required, MaxLength(1000)]
    public string Message { get; set; } = "";

    [MaxLength(30)]
    public string Type { get; set; } = "Information";

    // Optional navigation destination
    [MaxLength(500)]
    public string? ActionUrl { get; set; }

    // Related existing entity ID
    public int? ReferenceId { get; set; }

    [MaxLength(50)]
    public string? ReferenceType { get; set; }

    public bool IsRead { get; set; } = false;

    public DateTime CreatedAtUtc { get; set; }
        = DateTime.UtcNow;
}