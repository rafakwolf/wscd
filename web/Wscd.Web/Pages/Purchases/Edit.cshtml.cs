using Microsoft.AspNetCore.Mvc;
using Wscd.Domain.Catalogs;
using Wscd.Domain.Purchases;
using Wscd.Services;
using Wscd.Services.Catalogs;
using Wscd.Services.Purchases;

namespace Wscd.Web.Pages.Purchases;

public sealed class EditModel(
    IPurchaseService purchases,
    ICatalogService<Supplier> suppliers,
    ICatalogService<Product> products,
    ICatalogService<CashAccount> cashAccounts) : DocumentFiltersModel
{
    [BindProperty(SupportsGet = true), FromRoute] public int? Id { get; set; }

    [BindProperty]
    public PurchaseHeaderInput Header { get; set; } = new();

    [BindProperty]
    public PurchaseLineInput Line { get; set; } = new();
    [BindProperty] public PurchaseCheckoutInput Checkout { get; set; } = new();

    public IReadOnlyList<Supplier> Suppliers { get; private set; } = [];
    public IReadOnlyList<Product> Products { get; private set; } = [];
    public IReadOnlyList<CashAccount> CashAccounts { get; private set; } = [];
    public Purchase? Current { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        Header.PurchaseDate = BrasiliaClock.Today;
        Line.Quantity = 1;
        await LoadAsync();
        return Id is not null && Current is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync(populateHeader: false);
            return Id is not null && Current is null ? NotFound() : Page();
        }

        var result = await purchases.SaveDraftAsync(Id ?? 0, Header.SupplierId, Header.PurchaseDate, Header.DueDate, Header.Notes);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, Message(result.ErrorCode));
            await LoadAsync(populateHeader: false);
            return Id is not null && Current is null ? NotFound() : Page();
        }

        TempData["StatusMessage"] = "Rascunho salvo.";
        return RedirectToPage("./Edit", MaintenanceRoute(result.PurchaseId));
    }

    public async Task<IActionResult> OnPostAddItemAsync()
    {
        if (Id is null)
        {
            return BadRequest();
        }

        var result = await purchases.AddItemAsync(Id.Value, Line.ProductId, Line.Quantity, Line.UnitCost);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, Message(result.ErrorCode));
            await LoadAsync();
            return Id is not null && Current is null ? NotFound() : Page();
        }

        TempData["StatusMessage"] = "Produto adicionado à compra.";
        return RedirectToPage("./Edit", MaintenanceRoute(Id));
    }

    public async Task<IActionResult> OnPostRemoveItemAsync(int itemId)
    {
        if (Id is null)
        {
            return BadRequest();
        }

        var result = await purchases.RemoveItemAsync(Id.Value, itemId);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, Message(result.ErrorCode));
            await LoadAsync();
            return Id is not null && Current is null ? NotFound() : Page();
        }

        TempData["StatusMessage"] = "Produto removido da compra.";
        return RedirectToPage("./Edit", MaintenanceRoute(Id));
    }

    public async Task<IActionResult> OnPostCompleteAsync()
    {
        if (Id is null)
        {
            return BadRequest();
        }
        if (!ModelState.IsValid)
        {
            await LoadAsync(populateHeader: false);
            return Current is null ? NotFound() : Page();
        }

        var result = await purchases.CompleteAsync(Id.Value, Checkout);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, Message(result.ErrorCode));
            await LoadAsync();
            return Id is not null && Current is null ? NotFound() : Page();
        }

        TempData["StatusMessage"] = Checkout.PayNow
            ? "Compra concluída. Estoque atualizado e pagamento registrado no Caixa."
            : "Compra concluída. Estoque atualizado e vencimentos registrados em Contas a pagar.";
        return RedirectToPage("./Edit", MaintenanceRoute(Id));
    }

    public async Task<IActionResult> OnPostReverseAsync(string? reason)
    {
        if (Id is not int id)
        {
            return NotFound();
        }

        var result = await purchases.ReverseAsync(id, reason);
        TempData[result.Succeeded ? "StatusMessage" : "ErrorMessage"] = result.Succeeded
            ? "Compra estornada. Estoque e títulos em aberto atualizados."
            : "Não foi possível estornar. Confira o motivo, os pagamentos e as saídas de estoque após a entrada.";
        return RedirectToPage("./Edit", MaintenanceRoute(id));
    }

    private async Task LoadAsync(bool populateHeader = true)
    {
        if (Id is int id)
        {
            Current = await purchases.FindAsync(id);
            if (Current is not null && populateHeader)
            {
                Header = new PurchaseHeaderInput
                {
                    SupplierId = Current.SupplierId,
                    PurchaseDate = Current.PurchaseDate,
                    DueDate = Current.DueDate,
                    Notes = Current.Notes
                };
            }
        }

        if (Current?.IsCompleted != true)
        {
            Suppliers = await suppliers.ListAsync(null);
        }
        else
        {
            Suppliers = [Current.Supplier];
        }
        if (Current is { IsCompleted: false })
        {
            Products = await products.ListAsync(null);
            CashAccounts = (await cashAccounts.ListAsync(null)).Where(account => !account.IsInactive).ToArray();
        }
    }

    private static string Message(string? errorCode) => errorCode switch
    {
        "InvalidPurchase" => "Informe um fornecedor e datas válidas.",
        "InvalidItem" => "Escolha um produto e informe quantidade e custo válidos. Cada produto pode aparecer uma vez.",
        "PurchaseIncomplete" => "Adicione pelo menos um produto e confira se o total é positivo.",
        "InvalidInstallments" => "Informe o primeiro vencimento e confira a quantidade e o intervalo das parcelas.",
        "InvalidPrice" => "Confira os valores de margem e preço de venda informados para cada item.",
        "InvalidPayment" => "Selecione uma conta caixa ativa e um meio para pagar à vista.",
        _ => "Não foi possível alterar esta compra. Atualize a página e confira a situação e os dados informados."
    };

    public sealed class PurchaseHeaderInput
    {
        public int SupplierId { get; set; }
        public DateOnly PurchaseDate { get; set; }
        public DateOnly? DueDate { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class PurchaseLineInput
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
    }
}
