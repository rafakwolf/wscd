using Wscd.Domain.Catalogs;
using Wscd.Domain.Purchases;
using Wscd.Services.Catalogs;
using Wscd.Services.Organizations;
using Wscd.Services.Sales;

namespace Wscd.Services.Purchases;

public sealed class PurchaseService(
    IPurchaseStore store,
    ICatalogService<Supplier> suppliers,
    ICatalogService<Product> products,
    ICurrentOrganization currentOrganization) : IPurchaseService
{
    private const decimal MaxPurchaseTotal = 9_999_999_999.99m;
    public Task<IReadOnlyList<PurchaseSummary>> ListAsync(bool? completed, DateOnly? from, DateOnly? to, string? search) =>
        store.ListAsync(completed, from, to, search?.Trim());

    public Task<Purchase?> FindAsync(int id) => store.FindAsync(id);
    public Task<IReadOnlyList<PurchaseReceiptRow>> ListReceiptRowsAsync(IReadOnlyList<int> purchaseIds) =>
        store.ListReceiptRowsAsync(purchaseIds);

    public async Task<PurchaseOperationResult> SaveDraftAsync(
        int id,
        int supplierId,
        DateOnly purchaseDate,
        DateOnly? dueDate,
        string? notes)
    {
        if (currentOrganization.OrganizationId is not Guid organizationId ||
            await suppliers.FindAsync(supplierId) is null || purchaseDate == default ||
            (dueDate is DateOnly due && due < purchaseDate))
        {
            return new PurchaseOperationResult(false, "InvalidPurchase");
        }

        var purchase = new Purchase
        {
            Id = id,
            OrganizationId = organizationId,
            SupplierId = supplierId,
            PurchaseDate = purchaseDate,
            DueDate = dueDate,
            Notes = NullIfBlank(notes)
        };

        return await store.SaveDraftAsync(purchase)
            ? new PurchaseOperationResult(true, PurchaseId: purchase.Id)
            : new PurchaseOperationResult(false, "PurchaseNotDraft");
    }

    public async Task<PurchaseOperationResult> AddItemAsync(int purchaseId, int productId, int quantity, decimal unitCost)
    {
        if (quantity <= 0 || unitCost < 0)
        {
            return new PurchaseOperationResult(false, "InvalidItem");
        }

        unitCost = decimal.Round(unitCost, 2, MidpointRounding.AwayFromZero);
        var purchase = await store.FindAsync(purchaseId);
        if (purchase is null || purchase.IsCompleted)
        {
            return new PurchaseOperationResult(false, "PurchaseNotDraft");
        }
        if (unitCost > 9_999_999_999.99m ||
            await products.FindAsync(productId) is null || purchase.Items.Any(item => item.ProductId == productId))
        {
            return new PurchaseOperationResult(false, "InvalidItem");
        }

        var item = new PurchaseItem { ProductId = productId, Quantity = quantity, UnitCost = unitCost };
        var lineTotal = LineTotal(item);
        if (lineTotal > MaxPurchaseTotal || purchase.Total + lineTotal > MaxPurchaseTotal)
        {
            return new PurchaseOperationResult(false, "InvalidItem");
        }

        return await store.AddItemAsync(purchaseId, item, lineTotal)
            ? new PurchaseOperationResult(true)
            : new PurchaseOperationResult(false, "PurchaseNotDraft");
    }

    public async Task<PurchaseOperationResult> RemoveItemAsync(int purchaseId, int itemId)
    {
        var purchase = await store.FindAsync(purchaseId);
        var item = purchase?.Items.SingleOrDefault(line => line.Id == itemId);
        if (purchase is null || purchase.IsCompleted || item is null)
        {
            return new PurchaseOperationResult(false, "PurchaseNotDraft");
        }

        return await store.RemoveItemAsync(purchaseId, itemId, LineTotal(item))
            ? new PurchaseOperationResult(true)
            : new PurchaseOperationResult(false, "PurchaseNotDraft");
    }

    public async Task<PurchaseOperationResult> CompleteAsync(int id, PurchaseCheckoutInput? input = null)
    {
        var purchase = await store.FindAsync(id);
        if (purchase is null || purchase.IsCompleted)
        {
            return new PurchaseOperationResult(false, "PurchaseNotDraft");
        }
        if (purchase.Items.Count == 0 || purchase.Total <= 0)
        {
            return new PurchaseOperationResult(false, "PurchaseIncomplete");
        }

        input ??= new PurchaseCheckoutInput();
        SalePaymentInput? payment = null;
        IReadOnlyList<Installment> installments = [];
        if (input.PayNow)
        {
            payment = new() { CashAccountId = input.CashAccountId, Method = input.Method, Amount = purchase.Total };
            if (!payment.IsValid(MaxPurchaseTotal))
            {
                return new PurchaseOperationResult(false, "InvalidPayment");
            }
        }
        else
        {
            if (purchase.DueDate is not DateOnly dueDate ||
                InstallmentSchedule.Build(purchase.Total, dueDate, input.Installments, input.IntervalDays) is not { } schedule)
            {
                return new PurchaseOperationResult(false, "InvalidInstallments");
            }
            installments = schedule;
        }
        if (input.Prices.Keys.Any(id => purchase.Items.All(item => item.Id != id)))
        {
            return new PurchaseOperationResult(false, "InvalidPrice");
        }

        var receivedDate = BrasiliaClock.Today;
        var receipts = new List<ProductReceipt>(purchase.Items.Count);
        foreach (var item in purchase.Items)
        {
            var product = await products.FindAsync(item.ProductId);
            if (product is null || item.Quantity <= 0 || item.UnitCost < 0)
            {
                return new PurchaseOperationResult(false, "InvalidItem");
            }

            input.Prices.TryGetValue(item.Id, out var price);
            var margin = price?.MarginPercent ?? product.MarginPercent;
            if (margin is < 0 or > 999_999.99m || decimal.Round(margin, 2) != margin)
            {
                return new PurchaseOperationResult(false, "InvalidPrice");
            }

            var salePrice = price?.SalePrice ?? (margin > 0
                ? decimal.Round(item.UnitCost + item.UnitCost * margin / 100, 2, MidpointRounding.AwayFromZero)
                : product.SalePrice);
            if (salePrice is < 0 or > MaxPurchaseTotal || decimal.Round(salePrice, 2) != salePrice)
            {
                return new PurchaseOperationResult(false, "InvalidPrice");
            }

            receipts.Add(new ProductReceipt(item.ProductId, item.Quantity, item.UnitCost, margin, salePrice,
                product.MarginPercent, product.SalePrice));
        }

        if (!await store.CompleteAsync(id, purchase.DueDate, receivedDate, receipts, installments, payment))
        {
            return new PurchaseOperationResult(false, "CheckoutConflict");
        }

        return new PurchaseOperationResult(true);
    }

    public async Task<PurchaseOperationResult> ReverseAsync(int id, string? reason)
    {
        var normalized = reason?.Trim();
        return normalized is { Length: > 0 and <= 240 } && await store.ReverseAsync(id, BrasiliaClock.Today, normalized)
            ? new PurchaseOperationResult(true)
            : new PurchaseOperationResult(false, "CannotReverse");
    }

    public async Task<PurchaseOperationResult> DeleteDraftAsync(int id) =>
        await store.DeleteDraftAsync(id)
            ? new PurchaseOperationResult(true)
            : new PurchaseOperationResult(false, "PurchaseNotDraft");

    private static decimal LineTotal(PurchaseItem item) =>
        decimal.Round(item.Quantity * item.UnitCost, 2, MidpointRounding.AwayFromZero);

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
