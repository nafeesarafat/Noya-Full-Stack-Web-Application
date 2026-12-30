
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class CustomerOrderDetailsModel : PageModel
{
    private readonly ShoppingApiClient _api;

    public CustomerOrderDetailsModel(
        ShoppingApiClient api)
    {
        _api = api;
    }

    public OrderDto? Order { get; set; }

    public string? ErrorMessage { get; set; }

    private string? Token =>
        HttpContext.Session.GetString("AuthToken");

    public async Task<IActionResult> OnGetAsync(
        int id,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(Token))
        {
            return RedirectToPage("/LoginPage");
        }

        if (id <= 0)
        {
            return RedirectToPage("/MyOrders");
        }

        try
        {
            Order = await _api.GetOrderAsync(
                id,
                Token!,
                ct);

            if (Order == null)
            {
                return NotFound();
            }

            return Page();
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode ==
                System.Net.HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            if (ex.StatusCode ==
                System.Net.HttpStatusCode.Unauthorized)
            {
                HttpContext.Session.Clear();
                return RedirectToPage("/LoginPage");
            }

            if (ex.StatusCode ==
                System.Net.HttpStatusCode.Forbidden)
            {
                return RedirectToPage("/LoginPage");
            }

            ErrorMessage = ex.Message;

            return Page();
        }
    }
}