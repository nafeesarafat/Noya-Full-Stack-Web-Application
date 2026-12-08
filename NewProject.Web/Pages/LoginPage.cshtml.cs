using System.Net;
using Microsoft.AspNetCore.Mvc;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class LoginPageModel : AuthPageModel
{
    public LoginPageModel(AuthApiClient api)
        : base(api)
    {
    }

    [BindProperty]
    public string Email { get; set; } = "";

    [BindProperty]
    public string Password { get; set; } = "";

    public async Task<IActionResult> OnPostAsync() 
    {
        try
        {
            var result = await Api.PostAsync(  // send req frm frontend to backend
                "api/login/login",
                new { Email, Password });

            Message = !string.IsNullOrWhiteSpace(result.Message)
                ? result.Message
                : (!result.Success
                    ? "Invalid email or password. Please try again."
                    : null);

            if (!result.Success ||
                string.IsNullOrWhiteSpace(result.Token))
            {
                if (string.IsNullOrWhiteSpace(Message))
                    Message = "Invalid email or password. Please try again.";

                return Page();
            }

            // Check role
            string role = result.Role ?? "";

            bool isAdmin = string.Equals(
                role,
                "Admin",
                StringComparison.OrdinalIgnoreCase);

            bool isCustomer = string.Equals(
                role,
                "Customer",
                StringComparison.OrdinalIgnoreCase);


            // 
            if (!isAdmin && !isCustomer)
            {
                Message = "Invalid account role.";
                return Page();
            }

            // Save login session
            HttpContext.Session.SetString(
                "AuthToken", result.Token);

            HttpContext.Session.SetString(
                "UserName",
                result.Name ?? (isAdmin ? "Administrator" : "Customer"));

            HttpContext.Session.SetString(
                "UserRole", role);

            if (!string.IsNullOrWhiteSpace(result.ProfileImage))
                HttpContext.Session.SetString(
                    "ProfileImage", result.ProfileImage);

            if (isAdmin)
            {
                return RedirectToPage("/Dashboard");
            }

            //

            return RedirectToPage("/Index");
        }
        catch (HttpRequestException ex) when (
            ex.StatusCode is HttpStatusCode.BadRequest
                or HttpStatusCode.Unauthorized
                or HttpStatusCode.Forbidden
                or HttpStatusCode.UnprocessableEntity)
        {
            Message = "Invalid email or password. Please check your credentials.";
            return Page();
        }
        catch (HttpRequestException)
        {
            Message = "Cannot connect to the API. Check that the backend is running.";
            return Page();
        }
        catch (TaskCanceledException)
        {
            Message = "The login request timed out. Please try again.";
            return Page();
        }

    }

}
