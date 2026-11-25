using Microsoft.EntityFrameworkCore;
using Wscd.Domain.Catalogs;
using Wscd.Services.Reports;

namespace Wscd.Data.Reports;

public sealed class CustomerBirthdayReportStore(WscdDbContext db) : ICustomerBirthdayReportStore
{
    public Task<IReadOnlyList<CustomerBirthdayRow>> ListByMonthAsync(int month, int fromDay, int throughDay) =>
        ListAsync(db.Customers
            .Where(customer => customer.BirthDate.HasValue && customer.BirthDate.Value.Month == month &&
                customer.BirthDate.Value.Day >= fromDay && customer.BirthDate.Value.Day <= throughDay)
            .OrderBy(customer => customer.BirthDate!.Value.Day));

    public Task<IReadOnlyList<CustomerBirthdayRow>> ListByBirthDateAsync(DateOnly from, DateOnly through) =>
        ListAsync(db.Customers
            .Where(customer => customer.BirthDate >= from && customer.BirthDate <= through)
            .OrderBy(customer => customer.BirthDate));

    private static async Task<IReadOnlyList<CustomerBirthdayRow>> ListAsync(IOrderedQueryable<Customer> customers) =>
        await customers.ThenBy(customer => customer.Name).ThenBy(customer => customer.Id)
            .Select(customer => new CustomerBirthdayRow(customer.Name, customer.BirthDate!.Value,
                customer.Address, customer.City, customer.Phone))
            .ToListAsync();
}
