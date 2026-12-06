using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class CustomerGroup
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(500)]
    public string Description { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
