
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models.Admin;
using NewProject.UI.Services;

namespace NewProject.UI.Pages.Admin;

public class ProfileModel : PageModel
{
    private readonly AdminManagementApiClient _api;
    private readonly IConfiguration _configuration;

    public ProfileModel(
        AdminManagementApiClient api,
        IConfiguration configuration)
    {
        _api = api;
        _configuration = configuration;
    }

    public AdminProfileDto Profile { get; set; } = new();

    public string? ProfileImageUrl { get; set; }

    [BindProperty]
    public AdminProfileForm Input { get; set; } = new();

    private string Token =>
        HttpContext.Session.GetString("AuthToken") ?? "";

    private bool IsAdmin =>
        !string.IsNullOrWhiteSpace(Token) &&
        HttpContext.Session.GetString("UserRole") == "Admin";

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (!IsAdmin)
            return RedirectToPage("/LoginPage");

        try
        {
            await LoadProfileAsync(ct);
            CopyProfileToForm();

            return Page();
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToPage("/Dashboard");
        }
    }

    public async Task<IActionResult> OnPostAsync(
        CancellationToken ct)
    {
        if (!IsAdmin)
            return RedirectToPage("/LoginPage");

        if (!ModelState.IsValid)
        {
            await ReloadProfileAsync(ct);
            return Page();
        }

        try
        {
            Profile = await _api.PutMultipartAsync<AdminProfileDto>(
                "api/admin/profile/me",
                Input.FullName,
                Input.PhoneNumber,
                Input.DateOfBirth,
                Input.Gender,
                Input.ProfileImage,
                Token,
                ct);

            // Update current admin session information.
            HttpContext.Session.SetString(
                "UserName",
                Profile.FullName);

            if (!string.IsNullOrWhiteSpace(Profile.ProfileImage))
            {
                HttpContext.Session.SetString(
                    "ProfileImage",
                    Profile.ProfileImage);
            }

            TempData["SuccessMessage"] =
                "Your profile has been updated successfully.";

            return Redirect("/admin/profile");
        }
        catch (HttpRequestException ex)
        {
            ModelState.AddModelError(
                string.Empty,
                ex.Message);

            await ReloadProfileAsync(ct);
            return Page();
        }
    }

    private async Task LoadProfileAsync(CancellationToken ct)
    {
        Profile = await _api.GetAsync<AdminProfileDto>(
            "api/admin/profile/me",
            Token,
            ct);

        BuildProfileImageUrl();
    }

    private async Task ReloadProfileAsync(CancellationToken ct)
    {
        try
        {
            await LoadProfileAsync(ct);
        }
        catch
        {
            Profile = new AdminProfileDto
            {
                FullName = Input.FullName,
                Email = "",
                Role = "Admin"
            };
        }
    }

    private void CopyProfileToForm()
    {
        Input.FullName = Profile.FullName;
        Input.PhoneNumber = Profile.PhoneNumber;
        Input.DateOfBirth = Profile.DateOfBirth;
        Input.Gender = Profile.Gender;
    }

    private void BuildProfileImageUrl()
    {
        if (string.IsNullOrWhiteSpace(Profile.ProfileImage))
        {
            ProfileImageUrl = null;
            return;
        }

        if (Uri.TryCreate(
            Profile.ProfileImage,
            UriKind.Absolute,
            out var absoluteUri))
        {
            ProfileImageUrl = absoluteUri.ToString();
            return;
        }

        var apiBaseUrl =
            _configuration["ApiSettings:BaseUrl"] ?? "";

        if (Uri.TryCreate(
            apiBaseUrl,
            UriKind.Absolute,
            out var baseUri))
        {
            ProfileImageUrl = new Uri(
                baseUri,
                Profile.ProfileImage.TrimStart('/')).ToString();
        }
    }
}
