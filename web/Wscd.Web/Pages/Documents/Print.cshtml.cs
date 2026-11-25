using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Wscd.Domain.Organizations;
using Wscd.Services.Organizations;
using Wscd.Services.Purchases;
using Wscd.Services.Quotations;
using Wscd.Services.Sales;

namespace Wscd.Web.Pages.Documents;

public sealed class PrintModel(SaleService sales, QuotationService quotations, IPurchaseService purchases,
    OrganizationSettingsService settings) : PageModel
{
    public PrintableDocument Document { get; private set; } = null!;
    public Organization? Company { get; private set; }

    public async Task<IActionResult> OnGetAsync(string kind, int id)
    {
        var document = kind switch
        {
            "venda" => await SaleAsync(id),
            "orcamento" => await QuotationAsync(id),
            "compra" => await PurchaseAsync(id),
            _ => null
        };
        if (document is null)
        {
            return NotFound();
        }
        Document = document;
        Company = await settings.FindAsync();
        return Page();
    }

    private async Task<PrintableDocument?> SaleAsync(int id)
    {
        var sale = await sales.FindAsync(id);
        return sale is { IsCompleted: true } ? new($"Comprovante de venda nº {id}", "/Sales/Edit", id, sale.Date,
            "Cliente", sale.Customer.Name, sale.IsCancelled ? "Cancelada" : sale.Returns.Count > 0 ? "Com devolução" : "Concluída",
            sale.Notes, sale.DocumentDiscountPercent,
            sale.Items.Select(item => new PrintLine(item.ProductName, item.Quantity, item.UnitPrice, item.Total)).ToArray(),
            sale.Total, sale.Returns.Sum(item => item.Items.Sum(line => line.Amount))) : null;
    }

    private async Task<PrintableDocument?> QuotationAsync(int id)
    {
        var quote = await quotations.FindAsync(id);
        return quote is not null ? new($"Orçamento nº {id}", "/Quotations/Edit", id, quote.Date,
            "Cliente", quote.Customer.Name, quote.IsCompleted ? "Concluído" : "Rascunho", quote.Notes,
            quote.DocumentDiscountPercent,
            quote.Items.OrderBy(item => item.Id).Select(item => new PrintLine(item.ProductName, item.Quantity, item.UnitPrice, item.Total)).ToArray(),
            quote.Total) : null;
    }

    private async Task<PrintableDocument?> PurchaseAsync(int id)
    {
        var purchase = await purchases.FindAsync(id);
        return purchase is { IsCompleted: true } ? new($"Compra nº {id}", "/Purchases/Edit", id, purchase.PurchaseDate,
            "Fornecedor", purchase.Supplier.Name, purchase.ReversedDate.HasValue ? "Estornada" : "Concluída", purchase.Notes,
            0m, purchase.Items.OrderBy(item => item.Id).Select(item => new PrintLine(item.Product.Name, item.Quantity,
                item.UnitCost, item.Quantity * item.UnitCost)).ToArray(), purchase.Total) : null;
    }
}

public sealed record PrintLine(string Product, int Quantity, decimal UnitPrice, decimal Total);
public sealed record PrintableDocument(string Title, string SourcePage, int Id, DateOnly Date, string PartyLabel,
    string Party, string Status, string? Notes, decimal Discount, IReadOnlyList<PrintLine> Lines, decimal Total,
    decimal Returned = 0m);
