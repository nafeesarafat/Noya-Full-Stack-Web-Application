using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class SupportMessage
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = "";

    [Required, MaxLength(256)]
    public string Email { get; set; } = "";

    [Required, MaxLength(150)]
    public string Subject { get; set; } = "";

    [Required, MaxLength(4000)]
    public string Message { get; set; } = "";

    [MaxLength(30)]
    public string Type { get; set; } = "Contact";

    [MaxLength(30)]
    public string Status { get; set; } = "New";

    public string? AdminReply { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? RepliedAtUtc { get; set; }
}
