
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class MyOrdersModel : PageModel
{
    private readonly ShoppingApiClient _api;

    public MyOrdersModel(ShoppingApiClient api)
    {
        _api = api;
    }

    public List<OrderDto> Orders { get; set; } = [];

    public string? ErrorMessage { get; set; }

    private string? Token =>
        HttpContext.Session.GetString("AuthToken");

    public async Task<IActionResult> OnGetAsync(
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
        {
            return RedirectToPage("/LoginPage");
        }

        try
        {
            Orders = await _api.GetOrdersAsync(
                Token!,
                ct);

            return Page();
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.Message;

            if (ex.StatusCode ==
                System.Net.HttpStatusCode.Unauthorized)
            {
                HttpContext.Session.Clear();
                return RedirectToPage("/LoginPage");
            }

            return Page();
        }
    }
}
