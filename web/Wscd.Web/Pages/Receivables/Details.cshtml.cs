using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Wscd.Domain.Catalogs;
using Wscd.Domain.Sales;
using Wscd.Services.Catalogs;
using Wscd.Services.Sales;

namespace Wscd.Web.Pages.Receivables;

public sealed class DetailsModel(ReceivableService receivables, ICatalogService<CashAccount> cashAccounts) : ReceivableFiltersModel
{
    [BindProperty(SupportsGet = true), FromRoute] public int Id { get; set; }
    [BindProperty] public SalePaymentInput Payment { get; set; } = new();

    public AccountReceivable? Account { get; private set; }
    public IReadOnlyList<CashAccount> CashAccounts { get; private set; } = [];
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        await LoadAsync();
        if (Account is null)
        {
            return NotFound();
        }

        Payment = new SalePaymentInput { Method = PaymentMethod.Cash, Amount = Account.Balance };
        return Page();
    }

    public async Task<IActionResult> OnPostReceiveAsync(Guid? expectedRevision)
    {
        var result = ModelState.IsValid && expectedRevision.HasValue
            ? await receivables.ReceiveAsync(Id, Payment, expectedRevision.Value)
            : TitleSettlement.InvalidPayment;
        if (result == TitleSettlement.Recorded)
        {
            TempData["StatusMessage"] = "Recebimento registrado no Caixa e saldo atualizado.";
            return RedirectToPage("./Details", new RouteValueDictionary(ListFilters) { ["id"] = Id });
        }

        Error = result switch
        {
            TitleSettlement.InvalidCashAccount => "Selecione uma conta caixa ativa da organização.",
            TitleSettlement.Conflict => "O saldo mudou. Confira o valor atualizado antes de registrar outro recebimento.",
            TitleSettlement.CancelledTitle => "Esta conta foi cancelada junto com a venda e não pode receber novas baixas.",
            _ => "Confira o valor efetivo e os ajustes. O valor menos juros e multa, mais o desconto, deve abater um valor positivo até o saldo do título."
        };
        await LoadAsync();
        return Account is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid? expectedRevision)
    {
        if (expectedRevision.HasValue && await receivables.DeleteManualAsync(Id, expectedRevision.Value))
        {
            TempData["StatusMessage"] = "Conta a receber excluída.";
            return RedirectToPage("./Index", ListFilters);
        }

        Error = "Não foi possível excluir este título.";
        await LoadAsync();
        return Account is null ? NotFound() : Page();
    }

    private async Task LoadAsync()
    {
        Account = await receivables.FindAsync(Id);
        if (Account is { IsCancelled: false, Balance: > 0 })
        {
            CashAccounts = (await cashAccounts.ListAsync(null)).Where(account => !account.IsInactive).ToArray();
        }
    }
}
