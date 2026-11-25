using Wscd.Domain.Catalogs;
using Wscd.Domain.Organizations;
using Wscd.Domain.Purchases;

namespace Wscd.Domain.Sales;

public sealed class CashEntry : IOrganizationScoped
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public int CashAccountId { get; set; }
    public CashAccount CashAccount { get; set; } = null!;
    public int? PurchaseId { get; set; }
    public Purchase? Purchase { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
    public bool IsExpense { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Document { get; set; }
}
