using Wscd.Domain.Sales;

namespace Wscd.Services.Sales;

public interface ISaleStore
{
    Task<IReadOnlyList<SaleSummary>> ListAsync(string? search, DateOnly? from, DateOnly? to, SaleStatus? status);
    Task<Sale?> FindAsync(int id);
    Task<bool> CreateAsync(Sale sale, Guid? quotationRevision = null);
    Task<bool> UpdateAsync(int id, Func<Sale, bool> change);
    Task<SaleCheckout> CheckoutAsync(Sale sale, IReadOnlyList<SalePayment> payments,
        IReadOnlyList<AccountReceivable> receivables, DateTimeOffset completedAt);
    Task<SaleCancellation> CancelAsync(Sale sale, SettlementReversal cancellation, SaleRefundPayment? refund);
    Task<SaleReturnResult> ReturnAsync(Sale sale, SaleReturn saleReturn);
    Task<bool> DeleteDraftAsync(int id);
}

public sealed record SaleSummary(int Id, DateOnly Date, string CustomerName, decimal Total, SaleStatus Status, bool HasReturns);

public enum SaleStatus { Draft, Completed, Cancelled }
public enum SaleCancellation { Cancelled, NotFound, InvalidSale, InvalidReason, Conflict, HasReturns, InvalidRefund }
public sealed record SaleRefundPayment(int CashAccountId, PaymentMethod Method);

public sealed class SalePaymentInput
{
    public PaymentMethod Method { get; set; }
    public int CashAccountId { get; set; }
    public decimal Amount { get; set; }
    public decimal Interest { get; set; }
    public decimal Penalty { get; set; }
    public decimal Discount { get; set; }

    internal bool IsValid(decimal maxAmount) => Enum.IsDefined(Method) && CashAccountId > 0 &&
        Amount > 0 && Amount <= maxAmount && decimal.Round(Amount, 2) == Amount;

    internal bool Settles(decimal balance, decimal maximum) =>
        IsValid(maximum) && new[] { Interest, Penalty, Discount }.All(value =>
            value >= 0 && value <= maximum && decimal.Round(value, 2) == value) &&
        Interest + Penalty <= Amount && Discount <= balance &&
        Amount - Interest - Penalty + Discount > 0 && Amount - Interest - Penalty + Discount <= balance;
}

public enum SaleCheckout { Completed, InvalidSale, InactiveSeller, InvalidCashAccount, InvalidPayments, PaymentTotalMismatch, InvalidDueDate, InvalidInstallments, CreditLimitExceeded, InsufficientStock, Conflict }
