namespace Wscd.Services.Reports;

public sealed record CustomerBirthdayRow(string Name, DateOnly BirthDate, string? Address, string? City, string? Phone);

public interface ICustomerBirthdayReportStore
{
    Task<IReadOnlyList<CustomerBirthdayRow>> ListByMonthAsync(int month, int fromDay, int throughDay);
    Task<IReadOnlyList<CustomerBirthdayRow>> ListByBirthDateAsync(DateOnly from, DateOnly through);
}

public sealed class CustomerBirthdayReportService(ICustomerBirthdayReportStore store)
{
    public async Task<IReadOnlyList<CustomerBirthdayRow>?> GetByMonthAsync(int month, int fromDay, int throughDay)
    {
        if (month is < 1 or > 12 || fromDay is < 1 or > 31 || throughDay is < 1 or > 31 || fromDay > throughDay)
        {
            return null;
        }

        return await store.ListByMonthAsync(month, fromDay, throughDay);
    }

    public async Task<IReadOnlyList<CustomerBirthdayRow>?> GetByBirthDateAsync(DateOnly from, DateOnly through)
    {
        if (from > through)
        {
            return null;
        }

        return await store.ListByBirthDateAsync(from, through);
    }
}
