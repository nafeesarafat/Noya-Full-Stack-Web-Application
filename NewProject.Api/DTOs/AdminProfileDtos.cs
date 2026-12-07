
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace NewProject.Api.DTOs.Admin;

public class AdminProfileResponse
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? ProfileImage { get; set; }
    public string Role { get; set; } = "Admin";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

public class UpdateAdminProfileRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = "";

    [Phone]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [StringLength(20)]
    public string? Gender { get; set; }

    public IFormFile? ProfileImage { get; set; }
}
