
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace NewProject.Api.DTOs;

public class RegistrationRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = "";

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = "";

    [Required]
    [MinLength(8)]
    [StringLength(128)]
    public string Password { get; set; } = "";

    [Required]
    [RegularExpression(
        "^(Male|Female)$",
        ErrorMessage = "Please select a valid gender.")]
    public string Gender { get; set; } = "";

    [Phone]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    public IFormFile? ProfileImage { get; set; }
}

public class VerifyEmailRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, RegularExpression(@"^\d{6}$")]
    public string Code { get; set; } = "";
}

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string Password { get; set; } = "";
}

public class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = "";

    [Required, MinLength(8), StringLength(128)]
    public string NewPassword { get; set; } = "";
}

public class VerifyPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, RegularExpression(@"^\d{6}$")]
    public string Code { get; set; } = "";
}

public class ResetPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, RegularExpression(@"^\d{6}$")]
    public string Code { get; set; } = "";

    [Required, MinLength(8), StringLength(128)]
    public string NewPassword { get; set; } = "";
}

public class ForgotPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";
}


// ========================================
// CUSTOMER PROFILE UPDATE
// ========================================

public class UpdateProfileRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = "";

    [Required]
    [RegularExpression("^(Male|Female)$")]
    public string Gender { get; set; } = "";

    [Phone]
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    public IFormFile? ProfileImage { get; set; }
}


// ========================================
// CUSTOMER PROFILE RESPONSE
// ========================================

public class CustomerProfileResponse
{
    public int Id { get; set; }

    public string CustomerCode { get; set; } = "";

    public string FullName { get; set; } = "";

    public string Email { get; set; } = "";

    public string? PhoneNumber { get; set; }

    public DateTime? DateOfBirth { get; set; }

    public string? Gender { get; set; }

    public string? ProfileImage { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}
