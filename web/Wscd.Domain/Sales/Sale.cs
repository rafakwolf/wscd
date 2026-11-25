using Wscd.Domain.Catalogs;
using Wscd.Domain.Organizations;
using Wscd.Domain.Quotations;
using System.Security.Cryptography;

namespace Wscd.Domain.Sales;

public sealed class Sale : IOrganizationScoped
{
    public int Id { get; set; }
    public Guid OrganizationId { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public int SellerId { get; set; }
    public Seller Seller { get; set; } = null!;
    public int? QuotationId { get; set; }
    public Quotation? Quotation { get; set; }
    public DateOnly Date { get; set; }
    public string? Notes { get; set; }
    public decimal DocumentDiscountPercent { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public DateTimeOffset? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }
    public string? CancelledByUserId { get; set; }
    public int? CancellationCashAccountId { get; set; }
    public CashAccount? CancellationCashAccount { get; set; }
    public PaymentMethod? CancellationMethod { get; set; }
    public Guid Revision { get; set; }
    public List<SaleItem> Items { get; } = [];
    public List<SalePayment> Payments { get; } = [];
    public List<SaleReturn> Returns { get; } = [];
    public List<AccountReceivable> Receivables { get; } = [];
    public Guid? ReceivableRevision => Receivables.Count switch
    {
        0 => null,
        1 => Receivables[0].Revision,
        _ => new Guid(SHA256.HashData(Receivables.OrderBy(account => account.Id)
            .SelectMany(account => account.Revision.ToByteArray()).ToArray()).AsSpan(0, 16))
    };
    public decimal Total => Items.Sum(item => item.Total);
    public bool IsCompleted => CompletedAtUtc is not null;
    public bool IsCancelled => CancelledAtUtc is not null;
    public int ReturnedQuantity(int itemId) => Returns.SelectMany(saleReturn => saleReturn.Items)
        .Where(item => item.SaleItemId == itemId).Sum(item => item.Quantity);
    public IEnumerable<SalePayment> ActivePayments() => Payments.Concat(Receivables.SelectMany(account => account.Payments))
        .Where(payment => payment.ReversedAtUtc is null);
}

public sealed class SaleItem : IOrganizationScoped, IPricedItem
{
    public int Id { get; set; }
    public Guid OrganizationId { get; set; }
    public int SaleId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal CommissionPercent { get; set; }
    public decimal Total { get; set; }
}

public sealed class SalePayment : IOrganizationScoped
{
    public int Id { get; set; }
    public Guid OrganizationId { get; set; }
    public int? SaleId { get; set; }
    public Sale? Sale { get; set; }
    public int CashAccountId { get; set; }
    public CashAccount CashAccount { get; set; } = null!;
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public decimal Interest { get; set; }
    public decimal Penalty { get; set; }
    public decimal Discount { get; set; }
    public decimal Principal => Amount - Interest - Penalty + Discount;
    public decimal PrincipalPaidInCash => Amount - Interest - Penalty;
    public DateTimeOffset ReceivedAtUtc { get; set; }
    public int? AccountReceivableId { get; set; }
    public AccountReceivable? Receivable { get; set; }
    public DateTimeOffset? ReversedAtUtc { get; set; }
    public string? ReversalReason { get; set; }
    public string? ReversedByUserId { get; set; }
}

public enum PaymentMethod { Cash = 1, Pix = 2, DebitCard = 3, CreditCard = 4 }
