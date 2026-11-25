using Microsoft.EntityFrameworkCore;
using Wscd.Services.Reports;

namespace Wscd.Data.Reports;

public sealed class CashMovementStore(WscdDbContext db) : ICashMovementStore
{
    public async Task<IReadOnlyList<CashMovement>> ListAsync(int? cashAccountId, DateTimeOffset? fromUtc, DateTimeOffset? toUtcExclusive,
        TitleSide? side = null, string? party = null)
    {
        var receipts = db.SalePayments.AsNoTracking().Where(payment => payment.Receivable != null || payment.Sale!.CompletedAtUtc != null);
        var expenses = db.PayablePayments.AsNoTracking();
        if (side == TitleSide.Receivable)
        {
            receipts = receipts.Where(payment => payment.AccountReceivableId != null);
        }
        if (party is not null)
        {
            var search = party.ToLowerInvariant();
            if (side != TitleSide.Payable)
            {
                receipts = receipts.Where(payment => payment.Receivable != null
                    ? payment.Receivable.Customer.Name.ToLower().Contains(search) ||
                      (payment.Receivable.Description != null && payment.Receivable.Description.ToLower().Contains(search)) ||
                      (payment.Receivable.Document != null && payment.Receivable.Document.ToLower().Contains(search))
                    : payment.Sale!.Customer.Name.ToLower().Contains(search));
            }
            if (side != TitleSide.Receivable)
            {
                expenses = expenses.Where(payment =>
                    payment.Payable.Supplier.Name.ToLower().Contains(search) ||
                    (payment.Payable.Description != null && payment.Payable.Description.ToLower().Contains(search)) ||
                    (payment.Payable.Document != null && payment.Payable.Document.ToLower().Contains(search)));
            }
        }
        if (cashAccountId is int accountId)
        {
            receipts = receipts.Where(payment => payment.CashAccountId == accountId ||
                (payment.ReversedAtUtc == null && (payment.Receivable != null
                    ? payment.Receivable.Sale!.CancellationCashAccountId : payment.Sale!.CancellationCashAccountId) == accountId));
            expenses = expenses.Where(payment => payment.CashAccountId == accountId);
        }
        // shortcut: load both filtered streams; page them together if volume outgrows the period filter.
        var entries = side == TitleSide.Payable ? [] : await receipts.Select(payment => new
        {
            Payment = payment,
            CancelledAtUtc = payment.Receivable != null ? payment.Receivable.Sale!.CancelledAtUtc : payment.Sale!.CancelledAtUtc,
            RefundCashAccountId = payment.Receivable != null ? payment.Receivable.Sale!.CancellationCashAccountId : payment.Sale!.CancellationCashAccountId,
            RefundCashAccountName = payment.Receivable != null ? payment.Receivable.Sale!.CancellationCashAccount!.Name : payment.Sale!.CancellationCashAccount!.Name,
            RefundMethod = payment.Receivable != null ? payment.Receivable.Sale!.CancellationMethod : payment.Sale!.CancellationMethod
        })
            .Select(entry => new
            {
                entry.Payment,
                entry.RefundCashAccountId,
                entry.RefundCashAccountName,
                entry.RefundMethod,
                ReversedAtUtc = entry.Payment.ReversedAtUtc ?? entry.CancelledAtUtc,
                IsSaleCancellation = entry.Payment.ReversedAtUtc == null && entry.CancelledAtUtc != null
            })
            .Where(entry =>
                ((fromUtc == null || entry.Payment.ReceivedAtUtc >= fromUtc) && (toUtcExclusive == null || entry.Payment.ReceivedAtUtc < toUtcExclusive)) ||
                (entry.ReversedAtUtc != null && (fromUtc == null || entry.ReversedAtUtc >= fromUtc) &&
                    (toUtcExclusive == null || entry.ReversedAtUtc < toUtcExclusive)))
            .OrderByDescending(entry => entry.Payment.Id)
            .Select(entry => new
            {
                Original = new CashMovement(entry.Payment.Receivable != null ? entry.Payment.Receivable.SaleId : entry.Payment.SaleId,
                    entry.Payment.ReceivedAtUtc, entry.Payment.CashAccount.Name,
                    entry.Payment.Receivable != null ? entry.Payment.Receivable.Customer.Name : entry.Payment.Sale!.Customer.Name,
                    entry.Payment.Method, entry.Payment.Amount, entry.Payment.AccountReceivableId, null)
                {
                    Description = entry.Payment.Receivable != null ? entry.Payment.Receivable.Description : null,
                    Document = entry.Payment.Receivable != null ? entry.Payment.Receivable.Document : null
                },
                entry.ReversedAtUtc,
                entry.IsSaleCancellation,
                entry.Payment.CashAccountId,
                RefundCashAccountId = entry.IsSaleCancellation ? entry.RefundCashAccountId : null,
                RefundCashAccountName = entry.IsSaleCancellation ? entry.RefundCashAccountName : null,
                RefundMethod = entry.IsSaleCancellation ? entry.RefundMethod : null
            })
            .ToListAsync();
        var exits = side == TitleSide.Receivable ? [] : await expenses.Where(payment =>
                ((fromUtc == null || payment.PaidAtUtc >= fromUtc) && (toUtcExclusive == null || payment.PaidAtUtc < toUtcExclusive)) ||
                (payment.ReversedAtUtc != null && (fromUtc == null || payment.ReversedAtUtc >= fromUtc) &&
                    (toUtcExclusive == null || payment.ReversedAtUtc < toUtcExclusive)))
            .OrderByDescending(payment => payment.Id)
            .Select(payment => new
            {
                Original = new CashMovement(null, payment.PaidAtUtc, payment.CashAccount.Name,
                    payment.Payable.Supplier.Name, payment.Method, payment.Amount, null, payment.AccountPayableId)
                {
                    Description = payment.Payable.Description,
                    Document = payment.Payable.Document
                },
                payment.ReversedAtUtc,
                IsSaleCancellation = false,
                payment.CashAccountId,
                RefundCashAccountId = (int?)null,
                RefundCashAccountName = (string?)null,
                RefundMethod = (Wscd.Domain.Sales.PaymentMethod?)null
            })
            .ToListAsync();

        bool InPeriod(DateTimeOffset time) => (fromUtc is null || time >= fromUtc) && (toUtcExclusive is null || time < toUtcExclusive);
        var movements = new List<CashMovement>();
        foreach (var item in entries.Concat(exits))
        {
            if ((cashAccountId is null || cashAccountId == item.CashAccountId) && InPeriod(item.Original.OccurredAt))
            {
                movements.Add(item.Original);
            }
            if (item.ReversedAtUtc is DateTimeOffset reversedAt && InPeriod(reversedAt) &&
                (cashAccountId is null || cashAccountId == (item.RefundCashAccountId ?? item.CashAccountId)))
            {
                movements.Add(item.Original with
                {
                    OccurredAt = reversedAt, IsReversal = true, IsSaleCancellation = item.IsSaleCancellation,
                    CashAccountName = item.RefundCashAccountName ?? item.Original.CashAccountName,
                    Method = item.RefundMethod ?? item.Original.Method
                });
            }
        }
        if (side is not null)
        {
            return movements;
        }
        var refundsQuery = db.SaleReturns.AsNoTracking().Where(item => item.RefundAmount > 0
                && (cashAccountId == null || item.CashAccountId == cashAccountId)
                && (fromUtc == null || item.ReturnedAtUtc >= fromUtc)
                && (toUtcExclusive == null || item.ReturnedAtUtc < toUtcExclusive));
        if (party is not null)
        {
            var search = party.ToLowerInvariant();
            refundsQuery = refundsQuery.Where(item => item.Sale.Customer.Name.ToLower().Contains(search));
        }
        var refunds = await refundsQuery
            .OrderByDescending(item => item.Id)
            .Select(item => new CashMovement(item.SaleId, item.ReturnedAtUtc, item.CashAccount!.Name, item.Sale.Customer.Name,
                item.RefundMethod!.Value, item.RefundAmount, null, null)
            { IsSaleReturn = true })
            .ToListAsync();
        movements.AddRange(refunds);
        var directEntries = db.CashEntries.AsNoTracking().Where(entry =>
            (cashAccountId == null || entry.CashAccountId == cashAccountId) &&
            (fromUtc == null || entry.OccurredAtUtc >= fromUtc) &&
            (toUtcExclusive == null || entry.OccurredAtUtc < toUtcExclusive));
        if (party is not null)
        {
            var search = party.ToLowerInvariant();
            directEntries = directEntries.Where(entry => entry.Description.ToLower().Contains(search) ||
                (entry.Document != null && entry.Document.ToLower().Contains(search)) ||
                (entry.Purchase != null && entry.Purchase.Supplier.Name.ToLower().Contains(search)));
        }

        movements.AddRange(await directEntries.Select(entry => new CashMovement(null, entry.OccurredAtUtc,
            entry.CashAccount.Name, entry.Purchase == null ? "—" : entry.Purchase.Supplier.Name, entry.Method, entry.Amount)
        {
            Description = entry.Description, Document = entry.Document, DirectExpense = entry.IsExpense, PurchaseId = entry.PurchaseId
        }).ToListAsync());
        return movements;
    }
}
