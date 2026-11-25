using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wscd.Services;
using Wscd.Services.Quotations;

namespace Wscd.Web.Pages.Reports.Quotations;

public sealed class IndexModel(QuotationService quotations) : PageModel
{
    [BindProperty(SupportsGet = true)] public DateOnly? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateOnly? To { get; set; }
    [BindProperty(SupportsGet = true)] public string? Customer { get; set; }

    public IReadOnlyList<QuotationSummary> Items { get; private set; } = [];
    public string? Error { get; private set; }

    public async Task OnGetAsync()
    {
        if (!Request.Query.ContainsKey(nameof(From)) && !Request.Query.ContainsKey(nameof(To)))
        {
            var today = BrasiliaClock.Today;
            From = new DateOnly(today.Year, today.Month, 1);
            To = today;
        }
        if (!ModelState.IsValid || From is null || To is null || From > To)
        {
            Error = "Informe um intervalo de datas válido.";
            return;
        }

        Items = await quotations.ListAsync(Customer, From, To, null);
    }
}
