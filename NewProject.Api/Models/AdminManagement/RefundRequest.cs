
using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class RefundRequest
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int UserId { get; set; }

    public decimal Amount { get; set; }

    [Required, MaxLength(1000)]
    public string Reason { get; set; } = "";

    [MaxLength(30)]
    public string Status { get; set; } = "Pending";

    [MaxLength(1000)]
    public string? AdminNote { get; set; }

    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ProcessedAtUtc { get; set; }
}
