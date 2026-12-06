using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models.AdminManagement;

public class RolePermission
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string RoleName { get; set; } = "";

    [Required, MaxLength(100)]
    public string PermissionKey { get; set; } = "";

    public bool IsAllowed { get; set; } = true;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
