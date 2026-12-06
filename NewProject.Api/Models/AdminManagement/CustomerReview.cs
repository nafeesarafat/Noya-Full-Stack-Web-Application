using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class CustomerReview
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int ProductId { get; set; }

    public int Rating { get; set; }

    [MaxLength(1500)]
    public string Comment { get; set; } = "";

    [MaxLength(30)]
    public string Status { get; set; } = "Pending";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
