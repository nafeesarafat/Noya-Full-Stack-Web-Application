using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NewProject.Api.Data;
using NewProject.Api.DTOs;
using NewProject.Api.Models;

namespace NewProject.Api.Services;

public class AuthService
{
    private readonly AppDbContext _db;
    private readonly GmailEmailSender _email;
    private readonly IConfiguration _config;
    private readonly ProfileImageStorage _profileImages;
    private readonly PasswordHasher<User> _hasher = new();
    public AuthService(
        AppDbContext db,
        GmailEmailSender email,
        IConfiguration config,
        ProfileImageStorage profileImages)
    {
        _db = db;
        _email = email;
        _config = config;
        _profileImages = profileImages;
    }

    private static string NormalizeEmail(string email) =>
        email.Trim().ToLowerInvariant();


    private static void ValidateDateOfBirth(DateTime? dateOfBirth)
    {
        if (dateOfBirth.HasValue &&
            dateOfBirth.Value.Date > DateTime.UtcNow.Date)
        {
            throw new InvalidOperationException(
                "Date of birth cannot be in the future.");
        }
    }


    private static string HashCode(string code) =>
        Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(code)));

    // generate a random 6 digit code
    private static string GenerateCode() =>
        RandomNumberGenerator.GetInt32(0, 1000000)
            .ToString("D6");

    // for comparison
    private static bool CodeMatches(string? storedHash, string code)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
            return false;

        byte[] stored;
        byte[] submitted;

        try
        {
            stored = Convert.FromHexString(storedHash);
            submitted = Convert.FromHexString(HashCode(code));
        }
        catch (FormatException)
        {
            return false;
        }

        return stored.Length == submitted.Length &&
               CryptographicOperations.FixedTimeEquals(
                   stored, submitted);
    }

    // registration method and verification email

    public async Task<string> RegisterAsync(
        RegistrationRequest request,
        CancellationToken ct)
    {
        string email = NormalizeEmail(request.Email);

        // CHECK EXISTING EMAIL

        if (await _db.Users.AnyAsync(
            u => u.Email == email, ct))
        {
            throw new InvalidOperationException(
                "An account with this email already exists.");
        }

        // VALIDATE GENDER

        string gender = request.Gender.Trim();

        if (gender != "Male" && gender != "Female")
        {
            throw new InvalidOperationException(
                "Invalid gender selection.");
        }

        // VALIDATE DATE OF BIRTH

        ValidateDateOfBirth(request.DateOfBirth);

        // GENERATE CUSTOMER CODE

        string customerCode =
            await GenerateCustomerCodeAsync(ct);

        DateTime now = DateTime.UtcNow;

        // CREATE CUSTOMER

        var user = new User
        {
            FullName = request.FullName.Trim(),

            Email = email,

            CustomerCode = customerCode,

            PhoneNumber = string.IsNullOrWhiteSpace(
                request.PhoneNumber)
                    ? null
                    : request.PhoneNumber.Trim(),

            DateOfBirth = request.DateOfBirth?.Date,

            Gender = gender,

            Role = "Customer",

            IsActive = true,

            IsDeleted = false,

            IsEmailVerified = false,

            FailedLoginAttempts = 0,

            CreatedAt = now,

            UpdatedAtUtc = null
        };

        // HASH PASSWORD

        user.PasswordHash = _hasher.HashPassword(
            user,
            request.Password);

        // GENERATE VERIFICATION CODE

        string code = GenerateCode();

        user.EmailVerificationCodeHash = HashCode(code);

        user.EmailVerificationExpiresAt =
            now.AddMinutes(10);

        // SAVE CUSTOMER

        _db.Users.Add(user);

        await _db.SaveChangesAsync(ct);

        // SEND VERIFICATION EMAIL

        try
        {
            await _email.SendCodeAsync(
                email,
                code,
                "Registration",
                ct);
        }
        catch
        {
            user.EmailVerificationCodeHash = null;

            user.EmailVerificationExpiresAt = null;

            await _db.SaveChangesAsync(
                CancellationToken.None);

            throw;
        }

        return "Registration successful. Check your email for the verification code.";
    }



    // verify email
    public async Task<string> VerifyEmailAsync(
        VerifyEmailRequest request,
        CancellationToken ct)
    {
        string email = NormalizeEmail(request.Email);

        var user = await _db.Users.SingleOrDefaultAsync(
    u => u.Email == email &&
         !u.IsDeleted,   // Ensure the user is not deleted
    ct);

        if (user == null)
            throw new InvalidOperationException(
                "Invalid email or verification code.");

        if (user.IsEmailVerified)
            return "Email is already verified.";

        if (user.EmailVerificationExpiresAt <= DateTime.UtcNow ||
            !CodeMatches(user.EmailVerificationCodeHash, request.Code))
        {
            throw new InvalidOperationException(
                "Invalid or expired verification code.");
        }

        user.IsEmailVerified = true;
        user.EmailVerificationCodeHash = null;
        user.EmailVerificationExpiresAt = null;

        await _db.SaveChangesAsync(ct);

        return "Email verified successfully. You can now log in.";
    }

    /// Login Service Section

    public async Task<(
        string Token,
        string Name,
        string Role,
        string? ProfileImage)> LoginAsync(
            LoginRequest request,
            CancellationToken ct)
    {
        string email = NormalizeEmail(request.Email);

        var user = await _db.Users.SingleOrDefaultAsync(
            u => u.Email == email,
            ct);

        // ACCOUNT NOT FOUND

        if (user == null)
        {
            throw new InvalidOperationException(
                "Invalid email or password.");
        }

        // ACCOUNT DISABLED OR DELETED

        if (!user.IsActive || user.IsDeleted)
        {
            throw new InvalidOperationException(
                "This account is currently unavailable.");
        }

        // VERIFY PASSWORD

        var result = _hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.Password);

        // FAILED LOGIN

        if (result == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;

            user.UpdatedAtUtc = DateTime.UtcNow;

            await _db.SaveChangesAsync(ct);

            throw new InvalidOperationException(
                "Invalid email or password.");
        }

        // EMAIL VERIFICATION

        if (!user.IsEmailVerified)
        {
            throw new InvalidOperationException(
                "Please verify your email before logging in.");
        }

        DateTime now = DateTime.UtcNow;

        // SUCCESSFUL LOGIN TRACKING

        user.FailedLoginAttempts = 0;

        user.LastLoginAtUtc = now;

        user.UpdatedAtUtc = now;

        // PASSWORD HASH UPGRADE IF REQUIRED

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _hasher.HashPassword(
                user,
                request.Password);
        }

        await _db.SaveChangesAsync(ct);

        // CREATE JWT

        string token = CreateJwt(user);

        return (
            token,
            user.FullName,
            user.Role,
            user.ProfileImage
        );
    }


    // Password Service Layer Section

    //change password
    public async Task<string> ChangePasswordAsync(
    int userId,
    ChangePasswordRequest request,
    CancellationToken ct)
    {
        var user = await _db.Users.FindAsync(
            new object[] { userId }, ct);

        if (user == null || user.IsDeleted || !user.IsActive)
        {
            throw new InvalidOperationException(
                "User account is unavailable.");
        }

        // VERIFY CURRENT PASSWORD

        if (_hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.CurrentPassword)
            == PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException(
                "Current password is incorrect.");
        }

        // PREVENT SAME PASSWORD

        if (_hasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            request.NewPassword)
            != PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException(
                "New password must be different from the current password.");
        }

        DateTime now = DateTime.UtcNow;

        // UPDATE PASSWORD

        user.PasswordHash = _hasher.HashPassword(
            user,
            request.NewPassword);

        // UPDATE SECURITY INFORMATION

        user.LastPasswordChangedAtUtc = now;

        user.FailedLoginAttempts = 0;

        user.UpdatedAtUtc = now;

        await _db.SaveChangesAsync(ct);

        return "Password changed successfully.";
    }


    // forgot password 
    public async Task<string> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken ct)
    {
        string email = NormalizeEmail(request.Email);

        var user = await _db.Users.SingleOrDefaultAsync(
         u => u.Email == email &&
         u.IsEmailVerified &&
         u.IsActive &&
         !u.IsDeleted,
         ct);

        // Same response for all 
        const string response =
            "If a verified account exists, a reset code has been sent.";

        if (user == null)
            return response;

        string code = GenerateCode();

        user.PasswordResetCodeHash = HashCode(code);
        user.PasswordResetExpiresAt =
            DateTime.UtcNow.AddMinutes(10);

        await _db.SaveChangesAsync(ct);

        try
        {
            await _email.SendCodeAsync(
                email, code, "PasswordReset", ct);
        }
        catch
        {
            user.PasswordResetCodeHash = null;
            user.PasswordResetExpiresAt = null;
            await _db.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        return response;
    }


    //verify password reset code and set new password
    public async Task<string> VerifyPasswordAsync(
        VerifyPasswordRequest request,
        CancellationToken ct)
    {
        string email = NormalizeEmail(request.Email);

        var user = await _db.Users.SingleOrDefaultAsync(
         u => u.Email == email &&
         u.IsEmailVerified &&
         u.IsActive &&
         !u.IsDeleted,
          ct);

        if (user == null ||
            user.PasswordResetExpiresAt <= DateTime.UtcNow ||
            !CodeMatches(user.PasswordResetCodeHash, request.Code))
        {
            throw new InvalidOperationException(
                "Invalid or expired reset code.");
        }

        return "Reset code is valid. You can now change your password.";
    }


    ///Reset password 
    public async Task<string> ResetPasswordAsync(
    ResetPasswordRequest request,
    CancellationToken ct)
    {
        string email = NormalizeEmail(request.Email);

        var user = await _db.Users.SingleOrDefaultAsync(
            u => u.Email == email &&
                 u.IsEmailVerified &&
                 u.IsActive &&
                 !u.IsDeleted,
            ct);

        if (user == null ||
            user.PasswordResetExpiresAt <= DateTime.UtcNow ||
            !CodeMatches(
                user.PasswordResetCodeHash,
                request.Code))
        {
            throw new InvalidOperationException(
                "Invalid or expired reset code.");
        }

        DateTime now = DateTime.UtcNow;

        user.PasswordHash = _hasher.HashPassword(
            user,
            request.NewPassword);

        user.PasswordResetCodeHash = null;

        user.PasswordResetExpiresAt = null;

        user.LastPasswordChangedAtUtc = now;

        user.FailedLoginAttempts = 0;

        user.UpdatedAtUtc = now;

        await _db.SaveChangesAsync(ct);

        return "Password reset successfully. Please log in.";
    }


    /// create JWT token for authenticated user ///
    private string CreateJwt(User user)
    {
        string key = _config["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "JWT key is not configured.");

        // Create a symmetric security key using the secret key
        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(key));


        // Create signing credentials using the security key and HMAC SHA256 algorithm
        var credentials = new SigningCredentials(
            signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };

        // token creation
        var token = new JwtSecurityToken(

            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(60),
            signingCredentials: credentials);


        // Generate the JWT token string and return it
        return new JwtSecurityTokenHandler().WriteToken(token);
    }



    // customer code generator


    private async Task<string> GenerateCustomerCodeAsync(
        CancellationToken ct)
    {
        string customerCode;

        do
        {
            string randomPart = Guid.NewGuid()
                .ToString("N")[..12]
                .ToUpperInvariant();

            customerCode = $"CUS-{randomPart}";

        }
        while (await _db.Users.AnyAsync(
            u => u.CustomerCode == customerCode, ct));

        return customerCode;
    }


}
