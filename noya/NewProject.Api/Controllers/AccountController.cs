
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.DTOs;
using NewProject.Api.Services;

namespace NewProject.Api.Controllers;

[ApiController]
[Route("api/account")]
[Authorize(Roles = "Customer")]
public class AccountController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ProfileImageStorage _profileImages;

    public AccountController(
        AppDbContext db,
        ProfileImageStorage profileImages)
    {
        _db = db;
        _profileImages = profileImages;
    }

    // =========================================
    // GET CUSTOMER PROFILE
    // =========================================

    [HttpGet("me")]
    public async Task<IActionResult> GetProfile(
        CancellationToken ct)
    {
        int id = GetUserId();

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                u => u.Id == id &&
                     u.Role == "Customer" &&
                     u.IsActive &&
                     !u.IsDeleted,
                ct);

        if (user == null)
            return NotFound(new MessageResponse
            {
                Message = "Customer account not found."
            });

        return Ok(ToProfileResponse(user));
    }

    // =========================================
    // UPDATE CUSTOMER PROFILE
    // =========================================

    [HttpPut("me")]
    public async Task<IActionResult> UpdateProfile(
        [FromForm] UpdateProfileRequest request,
        CancellationToken ct)
    {
        int id = GetUserId();

        var user = await _db.Users.FirstOrDefaultAsync(
            u => u.Id == id &&
                 u.Role == "Customer" &&
                 u.IsActive &&
                 !u.IsDeleted,
            ct);

        if (user == null)
        {
            return NotFound(new MessageResponse
            {
                Message = "Customer account not found."
            });
        }

        // VALIDATE GENDER

        string gender = request.Gender.Trim();

        if (gender != "Male" && gender != "Female")
        {
            return BadRequest(new MessageResponse
            {
                Message = "Invalid gender."
            });
        }

        // VALIDATE DATE OF BIRTH

        if (request.DateOfBirth.HasValue &&
            request.DateOfBirth.Value.Date > DateTime.UtcNow.Date)
        {
            return BadRequest(new MessageResponse
            {
                Message = "Date of birth cannot be in the future."
            });
        }

        // UPDATE BASIC INFORMATION

        user.FullName = request.FullName.Trim();

        user.Gender = gender;

        user.PhoneNumber =
            string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null
                : request.PhoneNumber.Trim();

        user.DateOfBirth = request.DateOfBirth?.Date;

        // PROFILE IMAGE

        if (request.ProfileImage != null)
        {
            user.ProfileImage = await _profileImages.SaveAsync(
                request.ProfileImage,
                ct);
        }

        // AUDIT

        user.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(ToProfileResponse(user));
    }

    // =========================================
    // GET AUTHENTICATED USER ID
    // =========================================

    private int GetUserId()
    {
        string? value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(value, out int id))
        {
            throw new UnauthorizedAccessException(
                "Invalid user identity.");
        }

        return id;
    }

    // =========================================
    // PROFILE RESPONSE MAPPING
    // =========================================

    private static CustomerProfileResponse ToProfileResponse(
        NewProject.Api.Models.User user)
    {
        return new CustomerProfileResponse
        {
            Id = user.Id,

            CustomerCode = user.CustomerCode ?? "",

            FullName = user.FullName,

            Email = user.Email,

            PhoneNumber = user.PhoneNumber,

            DateOfBirth = user.DateOfBirth,

            Gender = user.Gender,

            ProfileImage = user.ProfileImage,

            IsActive = user.IsActive,

            CreatedAt = user.CreatedAt,

            UpdatedAtUtc = user.UpdatedAtUtc
        };
    }
}
