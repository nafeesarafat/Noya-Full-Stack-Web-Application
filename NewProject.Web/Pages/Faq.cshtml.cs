
using Microsoft.AspNetCore.Mvc.RazorPages;
using NewProject.UI.Models;
using NewProject.UI.Services;

namespace NewProject.UI.Pages;

public class FaqModel : PageModel
{
    private readonly ShoppingApiClient _api;

    public FaqModel(ShoppingApiClient api)
    {
        _api = api;
    }

    public List<FaqDto> Faqs { get; set; } = [];

    public async Task OnGetAsync(
        CancellationToken ct)
    {
        try
        {
            Faqs = await _api.GetFaqsAsync(ct);
        }
        catch (HttpRequestException)
        {
            Faqs = [];
        }
    }
}
