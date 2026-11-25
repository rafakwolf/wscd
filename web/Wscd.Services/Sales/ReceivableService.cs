using Wscd.Domain.Catalogs;
using Wscd.Domain.Sales;
using Wscd.Services.Catalogs;
using Wscd.Services.Organizations;

namespace Wscd.Services.Sales;

public sealed class ReceivableService(IReceivableStore store, ICatalogService<Customer> customers, ICurrentOrganization organization)
{
    public Task<IReadOnlyList<ReceivableSummary>> ListAsync(string? customer, DateOnly? from, DateOnly? to,
        TitleStatus? status, DateOnly today) => store.ListAsync(customer?.Trim(), from, to, status, today);

    public Task<AccountReceivable?> FindAsync(int id) => store.FindAsync(id);

    public async Task<int?> CreateAsync(ManualTitleInput input)
    {
        if (organization.OrganizationId is not Guid organizationId || !input.IsValid(999_999_999_999.99m) ||
            await customers.FindAsync(input.PartyId) is null)
        {
            return null;
        }

        if (InstallmentSchedule.Build(input.Amount, input.DueDate, input.Installments, input.IntervalDays) is not { } schedule)
        {
            return null;
        }

        var accounts = schedule.Select(installment => new AccountReceivable
        {
            OrganizationId = organizationId,
            CustomerId = input.PartyId,
            Description = input.Description!.Trim(),
            Document = string.IsNullOrWhiteSpace(input.Document) ? null : input.Document.Trim(),
            IssueDate = input.IssueDate,
            DueDate = installment.DueDate,
            Amount = installment.Amount,
            Balance = installment.Amount,
            Revision = Guid.NewGuid()
        }).ToArray();
        return await store.CreateAsync(accounts) ? accounts[0].Id : null;
    }

    public async Task<bool> UpdateManualAsync(int id, ManualTitleInput input, Guid expectedRevision)
    {
        if (!input.IsValid(999_999_999_999.99m) || await customers.FindAsync(input.PartyId) is null)
        {
            return false;
        }

        return await store.UpdateManualAsync(new AccountReceivable
        {
            Id = id,
            CustomerId = input.PartyId,
            Description = input.Description!.Trim(),
            Document = string.IsNullOrWhiteSpace(input.Document) ? null : input.Document.Trim(),
            IssueDate = input.IssueDate,
            DueDate = input.DueDate,
            Amount = input.Amount,
            Balance = input.Amount
        }, expectedRevision);
    }

    public Task<bool> DeleteManualAsync(int id, Guid expectedRevision) => store.DeleteManualAsync(id, expectedRevision);

    public async Task<TitleSettlement> ReceiveAsync(int id, SalePaymentInput payment, Guid expectedRevision)
    {
        var account = await store.FindAsync(id);
        if (account is null)
        {
            return TitleSettlement.NotFound;
        }
        if (account.IsCancelled)
        {
            return TitleSettlement.CancelledTitle;
        }
        if (account.Revision != expectedRevision)
        {
            return TitleSettlement.Conflict;
        }
        if (!payment.Settles(account.Balance, 999_999_999_999.99m))
        {
            return TitleSettlement.InvalidPayment;
        }

        return await store.ReceiveAsync(account, new SalePayment
        {
            OrganizationId = account.OrganizationId,
            AccountReceivableId = account.Id,
            CashAccountId = payment.CashAccountId,
            Method = payment.Method,
            Amount = payment.Amount,
            Interest = payment.Interest,
            Penalty = payment.Penalty,
            Discount = payment.Discount,
            ReceivedAtUtc = DateTimeOffset.UtcNow
        });
    }

    public async Task<TitleSettlement> ReverseAsync(int id, int paymentId, ReversalInput input, string? userId)
    {
        if (input.Build(userId) is not { } reversal)
        {
            return TitleSettlement.InvalidReversal;
        }

        var account = await store.FindAsync(id);
        if (account?.Payments.SingleOrDefault(payment => payment.Id == paymentId) is not { } original)
        {
            return TitleSettlement.NotFound;
        }
        if (account.IsCancelled)
        {
            return TitleSettlement.CancelledTitle;
        }
        if (original.ReversedAtUtc.HasValue)
        {
            return TitleSettlement.AlreadyReversed;
        }
        if (account.Revision != input.Revision)
        {
            return TitleSettlement.Conflict;
        }
        if (account.Sale is { Returns.Count: > 0 } sale)
        {
            var relatedPayments = sale.Receivables.Where(title => title.Id != account.Id).SelectMany(title => title.Payments);
            var netReceived = sale.Payments.Concat(account.Payments).Concat(relatedPayments).Where(payment => payment.ReversedAtUtc is null)
                .Sum(payment => payment.PrincipalPaidInCash) - sale.Returns.Sum(saleReturn => saleReturn.RefundAmount);
            if (original.PrincipalPaidInCash > netReceived)
            {
                return TitleSettlement.RefundedSale;
            }
        }

        return await store.ReverseAsync(account, original, reversal);
    }
}
