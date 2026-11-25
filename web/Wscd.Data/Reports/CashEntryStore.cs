using Microsoft.EntityFrameworkCore;
using Wscd.Domain.Sales;
using Wscd.Services.Sales;

namespace Wscd.Data.Reports;

public sealed class CashEntryStore(WscdDbContext db) : ICashEntryStore
{
    public async Task<bool> AddAsync(CashEntry entry)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (!await db.LockActiveCashAccountAsync(entry.OrganizationId, entry.CashAccountId))
        {
            return false;
        }

        db.CashEntries.Add(entry);
        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
