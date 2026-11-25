using Wscd.Domain.Sales;
using Wscd.Services.Organizations;

namespace Wscd.Services.Sales;

public interface ICashEntryStore
{
    Task<bool> AddAsync(CashEntry entry);
}

public sealed class CashEntryService(ICashEntryStore store, ICurrentOrganization organization)
{
    public Task<bool> AddAsync(Guid id, DateOnly date, bool isExpense, string? description, string? document,
        SalePaymentInput payment)
    {
        if (id == Guid.Empty || organization.OrganizationId is not Guid organizationId ||
            date == default || date > BrasiliaClock.Today ||
            string.IsNullOrWhiteSpace(description) || description.Trim().Length > 160 || document?.Trim().Length > 80 ||
            !payment.IsValid(9_999_999_999.99m))
        {
            return Task.FromResult(false);
        }

        return store.AddAsync(new CashEntry
        {
            Id = id, OrganizationId = organizationId, CashAccountId = payment.CashAccountId, Method = payment.Method,
            Amount = payment.Amount, Description = description.Trim(),
            Document = string.IsNullOrWhiteSpace(document) ? null : document.Trim(),
            IsExpense = isExpense, OccurredAtUtc = date == BrasiliaClock.Today
                ? DateTimeOffset.UtcNow : BrasiliaClock.StartOfDayUtc(date)
        });
    }
}
