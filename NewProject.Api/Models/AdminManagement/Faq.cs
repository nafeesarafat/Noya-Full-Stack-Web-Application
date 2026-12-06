using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class Faq
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Question { get; set; } = "";

    [Required, MaxLength(3000)]
    public string Answer { get; set; } = "";

    [MaxLength(100)]
    public string Category { get; set; } = "General";

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
