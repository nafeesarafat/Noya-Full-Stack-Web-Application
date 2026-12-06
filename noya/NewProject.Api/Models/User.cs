
using System.ComponentModel.DataAnnotations;

namespace NewProject.Api.Models;

public class User
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = "";

    [Required]
    [MaxLength(256)]
    public string Email { get; set; } = "";

    [Required]
    public string PasswordHash { get; set; } = "";

    [MaxLength(20)]
    public string Role { get; set; } = "Customer";

    [MaxLength(20)]
    public string? CustomerCode { get; set; }

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    public DateTime? DateOfBirth { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; } = false;

    public bool IsEmailVerified { get; set; } = false;

    public string? EmailVerificationCodeHash { get; set; }

    public DateTime? EmailVerificationExpiresAt { get; set; }

    public string? PasswordResetCodeHash { get; set; }

    public DateTime? PasswordResetExpiresAt { get; set; }

    public int FailedLoginAttempts { get; set; } = 0;

    public DateTime? LastLoginAtUtc { get; set; }

    public DateTime? LastPasswordChangedAtUtc { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    [MaxLength(20)]
    public string? Gender { get; set; }

    [MaxLength(500)]
    public string? ProfileImage { get; set; }
}
