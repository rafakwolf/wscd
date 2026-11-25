using Wscd.Domain.Purchases;
using Wscd.Domain.Sales;

namespace Wscd.Services.Purchases;

public interface IPurchaseService
{
    Task<IReadOnlyList<PurchaseSummary>> ListAsync(bool? completed, DateOnly? from, DateOnly? to, string? search);
    Task<Purchase?> FindAsync(int id);
    Task<IReadOnlyList<PurchaseReceiptRow>> ListReceiptRowsAsync(IReadOnlyList<int> purchaseIds);
    Task<PurchaseOperationResult> SaveDraftAsync(int id, int supplierId, DateOnly purchaseDate, DateOnly? dueDate, string? notes);
    Task<PurchaseOperationResult> AddItemAsync(int purchaseId, int productId, int quantity, decimal unitCost);
    Task<PurchaseOperationResult> RemoveItemAsync(int purchaseId, int itemId);
    Task<PurchaseOperationResult> CompleteAsync(int id, PurchaseCheckoutInput? input = null);
    Task<PurchaseOperationResult> ReverseAsync(int id, string? reason);
    Task<PurchaseOperationResult> DeleteDraftAsync(int id);
}

public sealed record PurchaseSummary(int Id, DateOnly PurchaseDate, string SupplierName, decimal Total, bool IsCompleted, DateOnly? ReversedDate = null);
public sealed record PurchaseReceiptRow(int PurchaseId, DateOnly Date, string Supplier, string Product,
    string? Barcode, int Quantity, decimal UnitCost, decimal? MarginPercent, decimal? SalePrice);

public sealed record PurchaseOperationResult(bool Succeeded, string? ErrorCode = null, int? PurchaseId = null);

public sealed class PurchaseCheckoutInput
{
    public bool PayNow { get; set; }
    public int CashAccountId { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public int Installments { get; set; } = 1;
    public int IntervalDays { get; set; } = 30;
    public Dictionary<int, PurchaseItemPrice> Prices { get; set; } = [];
}

public sealed class PurchaseItemPrice
{
    public decimal? MarginPercent { get; set; }
    public decimal? SalePrice { get; set; }
}
