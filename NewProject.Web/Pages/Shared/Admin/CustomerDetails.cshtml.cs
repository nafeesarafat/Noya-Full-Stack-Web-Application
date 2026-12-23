using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models.Admin;
using NewProject.UI.Services;

namespace NewProject.UI.Pages.Admin;

public class CustomerDetailsModel : PageModel
{
    private readonly AdminManagementApiClient _api;

    public CustomerDetailsModel(AdminManagementApiClient api)
    {
        _api = api;
    }

    public CustomerDetailResponse Result { get; set; } = new();

    [BindProperty]
    public string FullName { get; set; } = "";

    [BindProperty]
    public string Email { get; set; } = "";

    [BindProperty]
    public string? PhoneNumber { get; set; }

    [BindProperty]
    public DateTime? DateOfBirth { get; set; }

    [BindProperty]
    public string? Gender { get; set; }

    [BindProperty]
    public bool IsActive { get; set; } = true;

    public async Task<IActionResult> OnGetAsync(
        int id,
        CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AuthToken");

        if (string.IsNullOrWhiteSpace(token) ||
            HttpContext.Session.GetString("UserRole") != "Admin")
        {
            return RedirectToPage("/LoginPage");
        }

        try
        {
            Result = await _api.GetAsync<CustomerDetailResponse>(
                $"api/admin/customers/{id}", token, ct);
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return Redirect("/admin/customers");
        }

        LoadEditFields();

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(
        int id,
        CancellationToken ct)
    {
        var token = HttpContext.Session.GetString("AuthToken");

        if (string.IsNullOrWhiteSpace(token) ||
            HttpContext.Session.GetString("UserRole") != "Admin")
        {
            return RedirectToPage("/LoginPage");
        }

        try
        {
            await _api.PutAsync(
                $"api/admin/customers/{id}",
                new
                {
                    FullName,
                    Email,
                    PhoneNumber,
                    DateOfBirth,
                    Gender,
                    IsActive
                },
                token,
                ct);

            TempData["SuccessMessage"] = "Customer information updated successfully.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage(new { id });
    }

    private void LoadEditFields()
    {
        FullName = Result.Customer.FullName;
        Email = Result.Customer.Email;
        PhoneNumber = Result.Customer.PhoneNumber;
        DateOfBirth = Result.Customer.DateOfBirth;
        Gender = Result.Customer.Gender;
        IsActive = Result.Customer.IsActive;
    }
}
