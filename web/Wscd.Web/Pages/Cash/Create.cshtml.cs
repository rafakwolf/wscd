using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wscd.Domain.Catalogs;
using Wscd.Domain.Sales;
using Wscd.Services;
using Wscd.Services.Catalogs;
using Wscd.Services.Sales;

namespace Wscd.Web.Pages.Cash;

public sealed class CreateModel(CashEntryService entries, ICatalogService<CashAccount> accounts) : PageModel
{
    [BindProperty] public Guid EntryId { get; set; } = Guid.NewGuid();
    [BindProperty] public DateOnly Date { get; set; } = BrasiliaClock.Today;
    [BindProperty] public bool IsExpense { get; set; }
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public string? Document { get; set; }
    [BindProperty] public SalePaymentInput Payment { get; set; } = new() { Method = PaymentMethod.Cash };

    public IReadOnlyList<CashAccount> CashAccounts { get; private set; } = [];

    public async Task OnGetAsync() =>
        CashAccounts = (await accounts.ListAsync(null)).Where(account => !account.IsInactive).ToArray();

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid && await entries.AddAsync(EntryId, Date, IsExpense, Description, Document, Payment))
        {
            TempData["StatusMessage"] = "Lançamento registrado no Caixa.";
            return RedirectToPage("./Index", new { From = Date.ToString("yyyy-MM-dd"), To = Date.ToString("yyyy-MM-dd") });
        }

        ModelState.AddModelError(string.Empty, "Confira os dados, a conta caixa ativa e se o lançamento já foi registrado.");
        await OnGetAsync();
        return Page();
    }
}
