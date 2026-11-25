using Wscd.Domain.Purchases;
using Wscd.Services.Sales;

namespace Wscd.Services.Purchases;

public interface IPurchaseStore
{
    Task<IReadOnlyList<PurchaseSummary>> ListAsync(bool? completed, DateOnly? from, DateOnly? to, string? search);
    Task<Purchase?> FindAsync(int id);
    Task<IReadOnlyList<PurchaseReceiptRow>> ListReceiptRowsAsync(IReadOnlyList<int> purchaseIds);
    Task<bool> SaveDraftAsync(Purchase purchase);
    Task<bool> AddItemAsync(int purchaseId, PurchaseItem item, decimal lineTotal);
    Task<bool> RemoveItemAsync(int purchaseId, int itemId, decimal lineTotal);
    Task<bool> CompleteAsync(int id, DateOnly? expectedDueDate, DateOnly receivedDate,
        IReadOnlyList<ProductReceipt> receipts, IReadOnlyList<Installment> installments, SalePaymentInput? payment);
    Task<bool> ReverseAsync(int id, DateOnly date, string reason);
    Task<bool> DeleteDraftAsync(int id);
}

public sealed record ProductReceipt(int ProductId, int Quantity, decimal UnitCost, decimal MarginPercent, decimal SalePrice,
    decimal PreviousMarginPercent, decimal PreviousSalePrice);
