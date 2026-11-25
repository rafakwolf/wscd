using Microsoft.EntityFrameworkCore;
using Wscd.Data.Inventory;
using Wscd.Domain.Purchases;
using Wscd.Domain.Sales;
using Wscd.Services.Purchases;
using Wscd.Services.Sales;

namespace Wscd.Data.Purchases;

public sealed class PurchaseStore(WscdDbContext db) : IPurchaseStore
{
    public async Task<IReadOnlyList<PurchaseSummary>> ListAsync(
        bool? completed,
        DateOnly? from,
        DateOnly? to,
        string? search)
    {
        var query = db.Purchases.AsNoTracking();
        if (completed is bool isCompleted)
        {
            query = query.Where(purchase => purchase.IsCompleted == isCompleted && purchase.ReversedDate == null);
        }
        if (from is DateOnly start)
        {
            query = query.Where(purchase => purchase.PurchaseDate >= start);
        }
        if (to is DateOnly end)
        {
            query = query.Where(purchase => purchase.PurchaseDate <= end);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLowerInvariant();
            query = query.Where(purchase => purchase.Supplier.Name.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(purchase => purchase.PurchaseDate)
            .ThenByDescending(purchase => purchase.Id)
            .Select(purchase => new PurchaseSummary(
                purchase.Id,
                purchase.PurchaseDate,
                purchase.Supplier.Name,
                purchase.Total,
                purchase.IsCompleted,
                purchase.ReversedDate))
            .ToListAsync();
    }

    public Task<Purchase?> FindAsync(int id) =>
        db.Purchases.AsNoTracking()
            .Include(purchase => purchase.Supplier)
            .Include(purchase => purchase.Items)
                .ThenInclude(item => item.Product)
            .SingleOrDefaultAsync(purchase => purchase.Id == id);

    public async Task<IReadOnlyList<PurchaseReceiptRow>> ListReceiptRowsAsync(IReadOnlyList<int> purchaseIds) =>
        purchaseIds.Count == 0 ? [] : await db.PurchaseItems.AsNoTracking()
            .Where(item => purchaseIds.Contains(item.PurchaseId) && item.Purchase.IsCompleted && item.Purchase.ReversedDate == null)
            .OrderByDescending(item => item.Purchase.PurchaseDate).ThenByDescending(item => item.PurchaseId).ThenBy(item => item.Product.Name)
            .Select(item => new PurchaseReceiptRow(item.PurchaseId, item.Purchase.PurchaseDate, item.Purchase.Supplier.Name,
                item.Product.Name, item.Product.Barcode, item.Quantity, item.UnitCost, item.MarginAtReceipt, item.SalePriceAtReceipt))
            .ToListAsync();

    public async Task<bool> SaveDraftAsync(Purchase purchase)
    {
        try
        {
            if (purchase.Id == 0)
            {
                db.Purchases.Add(purchase);
            }
            else
            {
                var updated = await db.Purchases
                    .Where(item => item.Id == purchase.Id && !item.IsCompleted)
                    .ExecuteUpdateAsync(update => update
                        .SetProperty(item => item.SupplierId, purchase.SupplierId)
                        .SetProperty(item => item.PurchaseDate, purchase.PurchaseDate)
                        .SetProperty(item => item.DueDate, purchase.DueDate)
                        .SetProperty(item => item.Notes, purchase.Notes));
                return updated == 1;
            }

            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool> AddItemAsync(int purchaseId, PurchaseItem item, decimal lineTotal)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var purchase = await db.Purchases
                .Where(purchase => purchase.Id == purchaseId && !purchase.IsCompleted)
                .Select(purchase => new { purchase.Id, purchase.OrganizationId })
                .SingleOrDefaultAsync();
            if (purchase is null)
            {
                return false;
            }

            var updated = await db.Purchases
                .Where(purchase => purchase.Id == purchaseId && !purchase.IsCompleted)
                .ExecuteUpdateAsync(update => update.SetProperty(purchase => purchase.Total, purchase => purchase.Total + lineTotal));
            if (updated != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            item.OrganizationId = purchase.OrganizationId;
            item.PurchaseId = purchase.Id;
            db.PurchaseItems.Add(item);
            await db.SaveChangesAsync();

            await transaction.CommitAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool> RemoveItemAsync(int purchaseId, int itemId, decimal lineTotal)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var deleted = await db.PurchaseItems
                .Where(item => item.Id == itemId && item.PurchaseId == purchaseId)
                .ExecuteDeleteAsync();
            if (deleted != 1)
            {
                return false;
            }

            var updated = await db.Purchases
                .Where(purchase => purchase.Id == purchaseId && !purchase.IsCompleted)
                .ExecuteUpdateAsync(update => update.SetProperty(purchase => purchase.Total, purchase => purchase.Total - lineTotal));
            if (updated != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            await transaction.CommitAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool> CompleteAsync(int id, DateOnly? expectedDueDate, DateOnly receivedDate,
        IReadOnlyList<ProductReceipt> receipts, IReadOnlyList<Installment> installments, SalePaymentInput? payment)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var completed = await db.Purchases
                .Where(item => item.Id == id && !item.IsCompleted && item.DueDate == expectedDueDate)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(item => item.IsCompleted, true)
                    .SetProperty(item => item.CompletedDate, receivedDate)
                    .SetProperty(item => item.IsPaidAtCheckout, payment != null));
            if (completed != 1)
            {
                return false;
            }

            var purchase = await db.Purchases
                .Include(item => item.Items)
                .SingleAsync(item => item.Id == id);
            if (purchase.Items.Count == 0 || purchase.Total <= 0 || !ReceiptsMatch(purchase.Items, receipts) ||
                (payment is null ? installments.Sum(item => item.Amount) != purchase.Total :
                    payment.Amount != purchase.Total || !await db.LockActiveCashAccountAsync(purchase.OrganizationId, payment.CashAccountId)))
            {
                await transaction.RollbackAsync();
                db.ChangeTracker.Clear();
                return false;
            }

            foreach (var receipt in receipts.OrderBy(item => item.ProductId))
            {
                var updated = await db.Products
                    .Where(product => product.Id == receipt.ProductId &&
                        product.MarginPercent == receipt.PreviousMarginPercent &&
                        product.SalePrice == receipt.PreviousSalePrice &&
                        product.Stock <= int.MaxValue - receipt.Quantity)
                    .ExecuteUpdateAsync(update => update
                        .SetProperty(product => product.Stock, product => product.Stock + receipt.Quantity)
                        .SetProperty(product => product.Cost, receipt.UnitCost)
                        .SetProperty(product => product.MarginPercent, receipt.MarginPercent)
                        .SetProperty(product => product.SalePrice, receipt.SalePrice)
                        .SetProperty(product => product.SupplierId, purchase.SupplierId)
                        .SetProperty(product => product.QuantityReceived, receipt.Quantity)
                        .SetProperty(product => product.ReceivedDate, receivedDate));
                if (updated != 1)
                {
                    await transaction.RollbackAsync();
                    db.ChangeTracker.Clear();
                    return false;
                }

                var line = purchase.Items.Single(item => item.ProductId == receipt.ProductId);
                line.StockRevisionAtReceipt = await db.Products.Where(product => product.Id == receipt.ProductId)
                    .Select(product => product.StockWithdrawalRevision).SingleAsync();
                line.MarginAtReceipt = receipt.MarginPercent;
                line.SalePriceAtReceipt = receipt.SalePrice;
                if (receipt.SalePrice != receipt.PreviousSalePrice)
                {
                    await PromotionStore.SyncPriceWithinTransactionAsync(db, receipt.ProductId, receipt.SalePrice);
                }
            }

            foreach (var installment in installments)
            {
                db.AccountsPayable.Add(new AccountPayable
                {
                    OrganizationId = purchase.OrganizationId,
                    PurchaseId = purchase.Id,
                    SupplierId = purchase.SupplierId,
                    CreatedDate = receivedDate <= installment.DueDate ? receivedDate : purchase.PurchaseDate,
                    DueDate = installment.DueDate,
                    Amount = installment.Amount,
                    Balance = installment.Amount,
                    Revision = Guid.NewGuid()
                });
            }
            if (payment is not null)
            {
                purchase.DueDate = null;
                db.CashEntries.Add(new CashEntry
                {
                    Id = Guid.NewGuid(), OrganizationId = purchase.OrganizationId, PurchaseId = id,
                    CashAccountId = payment.CashAccountId, Method = payment.Method, Amount = payment.Amount,
                    OccurredAtUtc = DateTimeOffset.UtcNow, IsExpense = true, Description = "Pagamento à vista"
                });
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch (Exception exception) when (FinancePersistence.IsWriteConflict(exception))
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool> ReverseAsync(int id, DateOnly date, string reason)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            var reversed = await db.Purchases
                .Where(purchase => purchase.Id == id && purchase.IsCompleted && !purchase.IsPaidAtCheckout &&
                    purchase.ReversedDate == null && purchase.Items.Any() &&
                    !purchase.Items.Any(line => line.StockRevisionAtReceipt == null))
                .ExecuteUpdateAsync(update => update.SetProperty(purchase => purchase.ReversedDate, date)
                    .SetProperty(purchase => purchase.ReversalReason, reason));
            if (reversed != 1)
            {
                return false;
            }

            var payables = db.AccountsPayable.Where(account => account.PurchaseId == id);
            if (await payables.AnyAsync(account => account.Payments.Any() || account.Balance != account.Amount))
            {
                return false;
            }
            await payables.ExecuteUpdateAsync(update => update.SetProperty(account => account.CancelledDate, date)
                .SetProperty(account => account.Balance, 0m).SetProperty(account => account.Revision, Guid.NewGuid()));

            var lines = await db.PurchaseItems.Where(line => line.PurchaseId == id).OrderBy(line => line.ProductId).ToListAsync();
            foreach (var line in lines)
            {
                var updated = await db.Products
                    .Where(product => product.Id == line.ProductId && product.Stock >= line.Quantity &&
                        product.StockWithdrawalRevision == line.StockRevisionAtReceipt)
                    .ExecuteUpdateAsync(update => update.SetProperty(product => product.Stock, product => product.Stock - line.Quantity));
                if (updated != 1)
                {
                    return false;
                }
            }

            await transaction.CommitAsync();
            return true;
        }
        catch (Exception exception) when (FinancePersistence.IsWriteConflict(exception))
        {
            return false;
        }
    }

    public async Task<bool> DeleteDraftAsync(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        try
        {
            var deletedItems = await db.PurchaseItems
                .Where(item => item.PurchaseId == id && !item.Purchase.IsCompleted)
                .ExecuteDeleteAsync();
            var deletedPurchase = await db.Purchases
                .Where(purchase => purchase.Id == id && !purchase.IsCompleted)
                .ExecuteDeleteAsync();
            if (deletedPurchase != 1)
            {
                await transaction.RollbackAsync();
                return false;
            }

            await transaction.CommitAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static bool ReceiptsMatch(IReadOnlyList<PurchaseItem> items, IReadOnlyList<ProductReceipt> receipts) =>
        items.Count == receipts.Count && items.All(item => receipts.Any(receipt =>
            receipt.ProductId == item.ProductId && receipt.Quantity == item.Quantity && receipt.UnitCost == item.UnitCost));
}
