
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class AccountModel : PageModel
{
    private readonly ShoppingApiClient _api;

    public AccountModel(ShoppingApiClient api)
    {
        _api = api;
    }

    [BindProperty]
    public UpdateProfileInput Input { get; set; } = new();

    public string Email { get; set; } = "";

    public string CustomerCode { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public string? Message { get; set; }

    [BindProperty]
    public IFormFile? ProfileImageUpload { get; set; }

    public string? ProfileImage { get; set; }

    private string? Token =>
        HttpContext.Session.GetString("AuthToken");

    // =========================================
    // GET PROFILE
    // =========================================

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return RedirectToPage("/LoginPage");

        try
        {
            var profile = await _api.GetProfileAsync(
                Token!, ct);

            LoadProfile(profile);

            return Page();
        }
        catch (HttpRequestException)
        {
            HttpContext.Session.Clear();

            return RedirectToPage("/LoginPage");
        }
    }

    // =========================================
    // UPDATE PROFILE
    // =========================================

    public async Task<IActionResult> OnPostAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
            return RedirectToPage("/LoginPage");

        if (Input.DateOfBirth.HasValue &&
            Input.DateOfBirth.Value.Date > DateTime.UtcNow.Date)
        {
            ModelState.AddModelError(
                "Input.DateOfBirth",
                "Date of birth cannot be in the future.");
        }

        if (!ModelState.IsValid)
        {
            await ReloadProfileAsync(ct);

            return Page();
        }

        try
        {
            var updatedProfile = await _api.UpdateProfileAsync(
                Input,
                Token!,
                ProfileImageUpload,
                ct);

            LoadProfile(updatedProfile);

            // UPDATE SESSION NAME

            HttpContext.Session.SetString(
                "UserName",
                updatedProfile.FullName);

            // UPDATE SESSION IMAGE

            if (!string.IsNullOrWhiteSpace(
                updatedProfile.ProfileImage))
            {
                HttpContext.Session.SetString(
                    "ProfileImage",
                    updatedProfile.ProfileImage);
            }

            TempData["SuccessMessage"] =
                "Your profile has been updated.";

            return RedirectToPage();
        }
        catch (HttpRequestException ex)
        {
            Message = ex.Message;

            await ReloadProfileAsync(ct);

            return Page();
        }
    }

    // =========================================
    // LOAD PROFILE INFORMATION
    // =========================================

    private void LoadProfile(CustomerProfileDto profile)
    {
        Input.FullName = profile.FullName;

        Input.Gender = profile.Gender ?? "";

        Input.PhoneNumber = profile.PhoneNumber;

        Input.DateOfBirth = profile.DateOfBirth;

        Email = profile.Email;

        CustomerCode = profile.CustomerCode;

        ProfileImage = profile.ProfileImage;

        CreatedAt = profile.CreatedAt;

        UpdatedAtUtc = profile.UpdatedAtUtc;
    }

    // =========================================
    // RELOAD PROFILE
    // =========================================

    private async Task ReloadProfileAsync(
        CancellationToken ct)
    {
        var profile = await _api.GetProfileAsync(
            Token!, ct);

        LoadProfile(profile);
    }

    // =========================================
    // LOGOUT
    // =========================================

    public IActionResult OnPostLogout()
    {
        HttpContext.Session.Clear();

        return RedirectToPage("/Index");
    }
}
