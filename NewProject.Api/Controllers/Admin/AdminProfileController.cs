
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewProject.Api.Data;
using NewProject.Api.DTOs.Admin;
using NewProject.Api.Services;

namespace NewProject.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/profile")]
[Authorize(Roles = "Admin")]
public class AdminProfileController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ProfileImageStorage _profileImages;

    public AdminProfileController(
        AppDbContext db,
        ProfileImageStorage profileImages)
    {
        _db = db;
        _profileImages = profileImages;
    }

    private int AdminId =>
        int.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id) ? id : 0;

    // GET: api/admin/profile/me
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile(
        CancellationToken ct)
    {
        var admin = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u =>
                u.Id == AdminId &&
                u.Role == "Admin" &&
                u.IsActive &&
                !u.IsDeleted,
                ct);

        if (admin == null)
            return NotFound(new { Message = "Admin account not found." });

        return Ok(ToResponse(admin));
    }

    // PUT: api/admin/profile/me
    [HttpPut("me")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UpdateMyProfile(
        [FromForm] UpdateAdminProfileRequest request,
        CancellationToken ct)
    {
        var admin = await _db.Users.FirstOrDefaultAsync(u =>
            u.Id == AdminId &&
            u.Role == "Admin" &&
            u.IsActive &&
            !u.IsDeleted,
            ct);

        if (admin == null)
            return NotFound(new { Message = "Admin account not found." });

        if (string.IsNullOrWhiteSpace(request.FullName))
            return BadRequest(new { Message = "Full name is required." });

        if (request.DateOfBirth.HasValue &&
            request.DateOfBirth.Value.Date > DateTime.UtcNow.Date)
        {
            return BadRequest(new
            {
                Message = "Date of birth cannot be in the future."
            });
        }

        var gender = string.IsNullOrWhiteSpace(request.Gender)
            ? null
            : request.Gender.Trim();

        if (gender != null &&
            gender != "Male" &&
            gender != "Female" &&
            gender != "Other")
        {
            return BadRequest(new
            {
                Message = "Please select a valid gender."
            });
        }

        admin.FullName = request.FullName.Trim();

        admin.PhoneNumber =
            string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null
                : request.PhoneNumber.Trim();

        admin.DateOfBirth = request.DateOfBirth?.Date;
        admin.Gender = gender;

        if (request.ProfileImage != null)
        {
            try
            {
                admin.ProfileImage = await _profileImages.SaveAsync(
                    request.ProfileImage,
                    ct);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { Message = ex.Message });
            }
        }

        admin.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(ToResponse(admin));
    }

    private static AdminProfileResponse ToResponse(
        NewProject.Api.Models.User admin)
    {
        return new AdminProfileResponse
        {
            Id = admin.Id,
            FullName = admin.FullName,
            Email = admin.Email,
            PhoneNumber = admin.PhoneNumber,
            DateOfBirth = admin.DateOfBirth,
            Gender = admin.Gender,
            ProfileImage = admin.ProfileImage,
            Role = admin.Role,
            IsActive = admin.IsActive,
            CreatedAt = admin.CreatedAt,
            LastLoginAtUtc = admin.LastLoginAtUtc,
            UpdatedAtUtc = admin.UpdatedAtUtc
        };
    }
}
