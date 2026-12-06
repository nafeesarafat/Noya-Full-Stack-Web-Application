using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models.Admin;
using NewProject.UI.Services;

namespace NewProject.UI.Pages.Admin;

public class CustomersModel : PageModel
{
    private readonly AdminManagementApiClient _api;

    public CustomersModel(AdminManagementApiClient api)
    {
        _api = api;
    }

    [BindProperty(SupportsGet = true)]
    public string Tab { get; set; } = "customers";

    [BindProperty(SupportsGet = true)]
    public string Search { get; set; } = "";

    [BindProperty(SupportsGet = true)]
    public string Filter { get; set; } = "";

    public string? ErrorMessage { get; set; }

    public CustomerStatistics Statistics { get; set; } = new();

    public CustomerListResponse Result { get; set; } = new();

    public List<CustomerGroupDto> Groups { get; set; } = [];

    public List<CustomerReviewDto> Reviews { get; set; } = [];

    [BindProperty]
    public int CustomerId { get; set; }

    [BindProperty]
    public int GroupId { get; set; }

    [BindProperty]
    public int ReviewId { get; set; }

    [BindProperty]
    public string ReviewStatus { get; set; } = "";

    [BindProperty]
    public string GroupName { get; set; } = "";

    [BindProperty]
    public string GroupDescription { get; set; } = "";

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostBlockAsync(CancellationToken ct)
    {
        return await UpdateCustomerStatusAsync("block", "Customer blocked successfully.", ct);
    }

    public async Task<IActionResult> OnPostUnblockAsync(CancellationToken ct)
    {
        return await UpdateCustomerStatusAsync("unblock", "Customer unblocked successfully.", ct);
    }

    public async Task<IActionResult> OnPostCreateGroupAsync(CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.PostAsync(
                "api/admin/customers/groups",
                new { Name = GroupName, Description = GroupDescription },
                GetToken(), ct);

            TempData["SuccessMessage"] = "Customer group created.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage("/Admin/Customers", new { Tab = "groups" });
    }

    public async Task<IActionResult> OnPostDeleteGroupAsync(int id, CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.DeleteAsync($"api/admin/customers/groups/{id}", GetToken(), ct);
            TempData["SuccessMessage"] = "Customer group deleted.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage("/Admin/Customers", new { Tab = "groups" });
    }

    public async Task<IActionResult> OnPostAddMemberAsync(CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.PostAsync(
                $"api/admin/customers/groups/{GroupId}/members",
                new { UserId = CustomerId },
                GetToken(), ct);

            TempData["SuccessMessage"] = "Customer added to group.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage("/Admin/Customers", new { Tab = "groups" });
    }

    public async Task<IActionResult> OnPostReviewAsync(CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.PutAsync(
                $"api/admin/customers/reviews/{ReviewId}/status",
                new { Status = ReviewStatus },
                GetToken(), ct);

            TempData["SuccessMessage"] = "Review status updated.";
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage("/Admin/Customers", new { Tab = "reviews" });
    }

    private async Task<IActionResult> UpdateCustomerStatusAsync(
        string status,
        string successMessage,
        CancellationToken ct)
    {
        if (!IsAdmin())
            return RedirectToPage("/LoginPage");

        try
        {
            await _api.PutAsync(
                $"api/admin/customers/{CustomerId}/{status}",
                new { },
                GetToken(), ct);

            TempData["SuccessMessage"] = successMessage;
        }
        catch (HttpRequestException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToPage("/Admin/Customers", new
        {
            Tab = "customers",
            Search,
            Filter
        });
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        try
        {
            var token = GetToken();

            Statistics = await _api.GetAsync<CustomerStatistics>(
                "api/admin/customers/statistics", token, ct);

            switch (Tab.ToLowerInvariant())
            {
                case "groups":
                    Groups = await _api.GetAsync<List<CustomerGroupDto>>(
                        "api/admin/customers/groups", token, ct);
                    break;

                case "reviews":
                    Reviews = await _api.GetAsync<List<CustomerReviewDto>>(
                        "api/admin/customers/reviews", token, ct);
                    break;

                default:
                    Tab = "customers";
                    var query =
                        $"api/admin/customers?search={Uri.EscapeDataString(Search ?? "")}" +
                        $"&filter={Uri.EscapeDataString(Filter ?? "")}";

                    Result = await _api.GetAsync<CustomerListResponse>(
                        query, token, ct);
                    break;
            }
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    private bool IsAdmin() =>
        !string.IsNullOrWhiteSpace(HttpContext.Session.GetString("AuthToken")) &&
        HttpContext.Session.GetString("UserRole") == "Admin";

    private string GetToken() =>
        HttpContext.Session.GetString("AuthToken") ?? "";
}