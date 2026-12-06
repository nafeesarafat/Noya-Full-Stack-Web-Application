using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class Notification
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    [Required, MaxLength(150)]
    public string Title { get; set; } = "";

    [Required, MaxLength(1000)]
    public string Message { get; set; } = "";

    [MaxLength(30)]
    public string Type { get; set; } = "Information";

    public bool IsRead { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
