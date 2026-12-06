
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class RegistrationPageModel : AuthPageModel
{
    public RegistrationPageModel(AuthApiClient api)
        : base(api)
    {
    }

    [BindProperty]
    public string FullName { get; set; } = "";

    [BindProperty]
    public string Email { get; set; } = "";

    [BindProperty]
    public string Password { get; set; } = "";

    [BindProperty]
    public string Gender { get; set; } = "";

    [BindProperty]
    public string? PhoneNumber { get; set; }

    [BindProperty]
    public DateTime? DateOfBirth { get; set; }

    [BindProperty]
    public IFormFile? ProfileImage { get; set; }

    public async Task<IActionResult> OnPostAsync(
        CancellationToken ct)
    {
        if (DateOfBirth.HasValue &&
            DateOfBirth.Value.Date > DateTime.UtcNow.Date)
        {
            ModelState.AddModelError(
                nameof(DateOfBirth),
                "Date of birth cannot be in the future.");
        }

        if (!ModelState.IsValid)
            return Page();

        try
        {
            var result = await Api.PostRegistrationAsync(
                "api/registration/registration",
                FullName,
                Email,
                Password,
                Gender,
                PhoneNumber,
                DateOfBirth,
                ProfileImage,
                ct);

            Message = result.Message;

            if (result.Success)
            {
                return RedirectToPage(
                    "/Verification",
                    new { email = Email });
            }

            return Page();
        }
        catch (HttpRequestException)
        {
            Message =
                "Cannot connect to the API. Please try again.";

            return Page();
        }
    }
}
