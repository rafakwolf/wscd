using Microsoft.EntityFrameworkCore;
using Wscd.Domain.Sales;
using Wscd.Services.Sales;

namespace Wscd.Data.Sales;

public sealed class ReceivableStore(WscdDbContext db) : IReceivableStore
{
    public async Task<IReadOnlyList<ReceivableSummary>> ListAsync(string? customer, DateOnly? from, DateOnly? to,
        TitleStatus? status, DateOnly today)
    {
        var query = db.AccountsReceivable.AsNoTracking();
        if (!string.IsNullOrEmpty(customer))
        {
            var search = customer.ToLowerInvariant();
            query = query.Where(account => account.Customer.Name.ToLower().Contains(search));
        }
        if (from is DateOnly start)
        {
            query = query.Where(account => account.DueDate >= start);
        }
        if (to is DateOnly end)
        {
            query = query.Where(account => account.DueDate <= end);
        }
        query = status switch
        {
            TitleStatus.Open => query.Where(account => account.Balance > 0),
            TitleStatus.Overdue => query.Where(account => account.Balance > 0 && account.DueDate < today),
            TitleStatus.Paid => query.Where(account => account.Balance == 0 &&
                (account.Sale == null || account.Sale.CancelledAtUtc == null)),
            TitleStatus.Cancelled => query.Where(account => account.Sale != null && account.Sale.CancelledAtUtc != null),
            _ => query
        };

        return await query.OrderBy(account => account.Balance == 0).ThenBy(account => account.DueDate).ThenBy(account => account.Id)
            .Select(account => new ReceivableSummary(account.Id, account.SaleId, account.Customer.Name,
                account.Description, account.DueDate, account.Amount, account.Balance,
                account.Sale != null && account.Sale.CancelledAtUtc != null))
            .ToListAsync();
    }

    public Task<AccountReceivable?> FindAsync(int id) => db.AccountsReceivable.AsNoTrackingWithIdentityResolution()
        .Include(account => account.Customer)
        .Include(account => account.Sale).ThenInclude(sale => sale!.Payments)
        .Include(account => account.Sale).ThenInclude(sale => sale!.Returns)
        .Include(account => account.Sale).ThenInclude(sale => sale!.Receivables).ThenInclude(title => title.Payments)
        .Include(account => account.Payments.OrderByDescending(payment => payment.Id)).ThenInclude(payment => payment.CashAccount)
        .AsSplitQuery()
        .SingleOrDefaultAsync(account => account.Id == id);

    public Task<bool> CreateAsync(IReadOnlyList<AccountReceivable> accounts) => db.CreateTitlesAsync(accounts);

    public async Task<bool> UpdateManualAsync(AccountReceivable account, Guid expectedRevision)
    {
        try
        {
            var updated = await db.AccountsReceivable
                .Where(current => current.Id == account.Id && current.SaleId == null &&
                    current.Revision == expectedRevision && !current.Payments.Any())
                .ExecuteUpdateAsync(update => update
                    .SetProperty(current => current.CustomerId, account.CustomerId)
                    .SetProperty(current => current.Description, account.Description)
                    .SetProperty(current => current.Document, account.Document)
                    .SetProperty(current => current.IssueDate, account.IssueDate)
                    .SetProperty(current => current.DueDate, account.DueDate)
                    .SetProperty(current => current.Amount, account.Amount)
                    .SetProperty(current => current.Balance, account.Balance)
                    .SetProperty(current => current.Revision, Guid.NewGuid()));
            return updated == 1;
        }
        catch (Exception exception) when (FinancePersistence.IsWriteConflict(exception))
        {
            return false;
        }
    }

    public async Task<bool> DeleteManualAsync(int id, Guid expectedRevision)
    {
        try
        {
            var deleted = await db.AccountsReceivable
                .Where(current => current.Id == id && current.SaleId == null &&
                    current.Revision == expectedRevision && !current.Payments.Any())
                .ExecuteDeleteAsync();
            return deleted == 1;
        }
        catch (Exception exception) when (FinancePersistence.IsWriteConflict(exception))
        {
            return false;
        }
    }

    public Task<TitleSettlement> ReceiveAsync(AccountReceivable account, SalePayment payment) =>
        db.RecordSettlementAsync(account.OrganizationId, payment.CashAccountId, () => db.AccountsReceivable
            .Where(current => current.Id == account.Id && current.Revision == account.Revision && current.Balance >= payment.Principal)
            .ExecuteUpdateAsync(update => update.SetProperty(current => current.Balance, current => current.Balance - payment.Principal)
                .SetProperty(current => current.Revision, Guid.NewGuid())), payment);

    public Task<TitleSettlement> ReverseAsync(AccountReceivable account, SalePayment payment, SettlementReversal reversal) =>
        db.ReverseSettlementAsync(
            () => db.AccountsReceivable.Where(current => current.Id == account.Id && current.Revision == account.Revision &&
                    current.Balance <= current.Amount - payment.Principal)
                .ExecuteUpdateAsync(update => update.SetProperty(current => current.Balance, current => current.Balance + payment.Principal)
                    .SetProperty(current => current.Revision, Guid.NewGuid())),
            () => db.SalePayments.Where(current => current.Id == payment.Id && current.AccountReceivableId == account.Id && current.ReversedAtUtc == null)
                .ExecuteUpdateAsync(update => update.SetProperty(current => current.ReversedAtUtc, reversal.AtUtc)
                    .SetProperty(current => current.ReversalReason, reversal.Reason).SetProperty(current => current.ReversedByUserId, reversal.UserId)),
            account.Sale is { } sale ? () => db.Sales.Where(current => current.Id == sale.Id &&
                    current.Revision == sale.Revision && current.CancelledAtUtc == null)
                .ExecuteUpdateAsync(update => update.SetProperty(current => current.Revision, Guid.NewGuid())) : null);
}
